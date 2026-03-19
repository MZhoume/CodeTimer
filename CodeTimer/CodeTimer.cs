using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace CodeTimer
{
    // ReSharper disable once UnusedMember.Global
    public static class CodeTimer
    {
        /// <summary>
        /// Evaluates the performance of <paramref name="action"/> using a custom <see cref="IOutput"/>.
        /// </summary>
        /// <param name="displayName">The display name shown in the output for this evaluation.</param>
        /// <param name="action">The action whose performance is measured.</param>
        /// <param name="iterationCount">The number of times <paramref name="action"/> is executed.</param>
        /// <param name="output">The output implementation to write results to.</param>
        public static void Evaluate(string displayName, Action action, int iterationCount, IOutput output)
        {
            if (output is null) throw new ArgumentNullException(nameof(output));

            Initialize(output);
            Monitor(displayName, iterationCount, action, output);
            End();
        }

        /// <summary>
        /// Evaluates the performance of <paramref name="action"/>, writing results to the console
        /// when <paramref name="isInConsole"/> is <c>true</c>, or to the debug output otherwise.
        /// </summary>
        /// <param name="displayName">The display name shown in the output for this evaluation.</param>
        /// <param name="action">The action whose performance is measured.</param>
        /// <param name="iterationCount">The number of times <paramref name="action"/> is executed.</param>
        /// <param name="isInConsole">
        /// If <c>true</c>, results are written to the console; otherwise they are written to the debug output.
        /// </param>
        public static void Evaluate(string displayName, Action action, int iterationCount, bool isInConsole = true)
        {
            IOutput output = isInConsole ? (IOutput)new ConsoleOutput() : new DebugOutput();
            Evaluate(displayName, action, iterationCount, output);
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryThreadCycleTime(IntPtr threadHandle, ref ulong cycleTime);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentThread();

        private static ulong GetCycleCount()
        {
            if (!OperatingSystem.IsWindows())
            {
                return 0;
            }

            ulong cycleCount = 0;
            QueryThreadCycleTime(GetCurrentThread(), ref cycleCount);
            return cycleCount;
        }

        private static void Initialize(IOutput output)
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.High;
            Thread.CurrentThread.Priority = ThreadPriority.Highest;

            output.WriteLine();

            // Warm up the JIT for the Monitor method before real measurements.
            Monitor("", 1, () => { }, output);
        }

        private static void End()
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Normal;
            Thread.CurrentThread.Priority = ThreadPriority.Normal;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced);
        }

        private static void Monitor(string name, int iteration, Action action, IOutput output)
        {
            if (string.IsNullOrEmpty(name)) return;

            var currentForeColor = output.ForegroundColor;
            output.ForegroundColor = ConsoleColor.Yellow;
            output.WriteLine($"{name}\t===========>");

            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced);
            var gcCounts = new int[GC.MaxGeneration + 1];
            for (var i = 0; i <= GC.MaxGeneration; i++)
            {
                gcCounts[i] = GC.CollectionCount(i);
            }

            output.ForegroundColor = ConsoleColor.Green;
            output.WriteLine("Start running...");
            output.ForegroundColor = currentForeColor;

            var watch = new Stopwatch();
            watch.Start();
            ulong cycleCount = GetCycleCount();
            for (var i = 0; i < iteration; i++) action();
            ulong cpuCycles = GetCycleCount() - cycleCount;
            watch.Stop();

            output.ForegroundColor = ConsoleColor.Green;
            output.WriteLine("End running...");

            output.WriteLine();
            output.ForegroundColor = ConsoleColor.Cyan;
            output.WriteLine("\t\t\t-------------------------");
            output.WriteLine($"\t\t\t|Time Elapsed:\t{watch.ElapsedMilliseconds:N0}ms\t|");
            output.WriteLine($"\t\t\t|CPU Cycles:\t{cpuCycles:N0}\t|");

            for (var i = 0; i <= GC.MaxGeneration; i++)
            {
                int count = GC.CollectionCount(i) - gcCounts[i];
                output.WriteLine($"\t\t\t|Gen {i}: \t{count}\t|");
            }

            output.WriteLine("\t\t\t-------------------------");
            output.ForegroundColor = ConsoleColor.Yellow;
            output.WriteLine($"\t\t\t\t\t\t<==========\t{name}");
            output.ForegroundColor = currentForeColor;
            output.WriteLine();
        }
    }
}
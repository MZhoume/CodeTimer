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
        public static void Evaluate(string displayName, Action action, int iterationCount, IOutput output)
        {
            if (displayName is null) throw new ArgumentNullException(nameof(displayName));
            if (action is null) throw new ArgumentNullException(nameof(action));
            if (iterationCount <= 0) throw new ArgumentOutOfRangeException(nameof(iterationCount), "iterationCount must be at least 1.");
            if (output is null) throw new ArgumentNullException(nameof(output));

            Initialize(output);
            Monitor(displayName, iterationCount, action, output);
            End();
        }

        /// <summary>
        /// Evaluates the performance of <paramref name="action"/>, writing results to the console
        /// when <paramref name="isInConsole"/> is <c>true</c>, or to the debug output otherwise.
        /// </summary>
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
            if (!QueryThreadCycleTime(GetCurrentThread(), ref cycleCount))
            {
                return 0;
            }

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
            ulong cycleCountStart = GetCycleCount();
            for (var i = 0; i < iteration; i++) action();
            ulong cycleCountEnd = GetCycleCount();
            ulong cpuCycles = cycleCountEnd >= cycleCountStart ? cycleCountEnd - cycleCountStart : 0;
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
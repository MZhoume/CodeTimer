using System;
using System.Diagnostics;

namespace CodeTimer
{
    internal sealed class DebugOutput : IOutput
    {
        public ConsoleColor ForegroundColor { get; set; }

        public void Write(string str) => Debug.Write(str);

        public void WriteLine() => Debug.WriteLine(string.Empty);

        public void WriteLine(string str) => Debug.WriteLine(str);
    }
}

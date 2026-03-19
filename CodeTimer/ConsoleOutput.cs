using System;

namespace CodeTimer
{
    internal sealed class ConsoleOutput : IOutput
    {
        public ConsoleColor ForegroundColor
        {
            get => Console.ForegroundColor;
            set => Console.ForegroundColor = value;
        }

        public void Write(string str) => Console.Write(str);

        public void WriteLine() => Console.WriteLine();

        public void WriteLine(string str) => Console.WriteLine(str);
    }
}

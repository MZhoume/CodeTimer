using System;

namespace CodeTimer
{
    public interface IOutput
    {
        ConsoleColor ForegroundColor { get; set; }

        void Write(string str);
        void WriteLine();
        void WriteLine(string str);
    }
}

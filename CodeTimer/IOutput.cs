using System;

namespace CodeTimer
{
    /// <summary>
    /// Defines an output target for <see cref="CodeTimer"/> evaluation results.
    /// </summary>
    public interface IOutput
    {
        /// <summary>Gets or sets the foreground color used for output.</summary>
        ConsoleColor ForegroundColor { get; set; }

        /// <summary>Writes the specified string to the output.</summary>
        /// <param name="str">The string to write.</param>
        void Write(string str);

        /// <summary>Writes an empty line to the output.</summary>
        void WriteLine();

        /// <summary>Writes the specified string followed by a line terminator to the output.</summary>
        /// <param name="str">The string to write.</param>
        void WriteLine(string str);
    }
}

using System;

namespace Dreamers.Dialogue.Compilation
{
    public sealed class DialogueGraphCompilerOptions
    {
        public const int DefaultMaximumNodeCount = 100000;
        public const int DefaultMaximumConnectionCount = 1000000;

        public int MaximumNodeCount { get; }
        public int MaximumConnectionCount { get; }

        public DialogueGraphCompilerOptions(int maximumNodeCount, int maximumConnectionCount)
        {
            if (maximumNodeCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumNodeCount));
            }

            if (maximumConnectionCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumConnectionCount));
            }

            MaximumNodeCount = maximumNodeCount;
            MaximumConnectionCount = maximumConnectionCount;
        }
    }
}
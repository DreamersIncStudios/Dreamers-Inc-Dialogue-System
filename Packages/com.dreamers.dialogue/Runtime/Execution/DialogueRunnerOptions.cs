namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueRunnerOptions
    {
        public const int DefaultMaximumNestedGraphDepth = 32;
        public const int DefaultMaximumNodeExecutions = 100000;

        public int MaximumNestedGraphDepth { get; }
        public int MaximumNodeExecutions { get; }

        public DialogueRunnerOptions(
            int maximumNestedGraphDepth = DefaultMaximumNestedGraphDepth,
            int maximumNodeExecutions = DefaultMaximumNodeExecutions)
        {
            if (maximumNestedGraphDepth < 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(maximumNestedGraphDepth));
            }

            if (maximumNodeExecutions < 1)
            {
                throw new System.ArgumentOutOfRangeException(nameof(maximumNodeExecutions));
            }

            MaximumNestedGraphDepth = maximumNestedGraphDepth;
            MaximumNodeExecutions = maximumNodeExecutions;
        }
    }
}
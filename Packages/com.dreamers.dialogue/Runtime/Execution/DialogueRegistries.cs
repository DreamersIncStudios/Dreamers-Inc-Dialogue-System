using System;
using System.Collections.Generic;
using Dreamers.Dialogue.Graph;

namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueNodeExecutorRegistry
    {
        private readonly Dictionary<NodeTypeId, IDialogueNodeExecutor> _executors =
            new Dictionary<NodeTypeId, IDialogueNodeExecutor>();

        public void Register(NodeTypeId nodeTypeId, IDialogueNodeExecutor executor)
        {
            if (!nodeTypeId.IsValid)
            {
                throw new ArgumentException("A valid node type ID is required.", nameof(nodeTypeId));
            }

            if (executor == null)
            {
                throw new ArgumentNullException(nameof(executor));
            }

            _executors[nodeTypeId] = executor;
        }

        public bool TryGet(NodeTypeId nodeTypeId, out IDialogueNodeExecutor executor)
        {
            return _executors.TryGetValue(nodeTypeId, out executor);
        }
    }

    public sealed class DialogueActionRegistry
    {
        private readonly Dictionary<string, Func<IDialogueAction>> _factories =
            new Dictionary<string, Func<IDialogueAction>>(StringComparer.Ordinal);

        public void Register(string actionId, Func<IDialogueAction> factory)
        {
            if (string.IsNullOrWhiteSpace(actionId))
            {
                throw new ArgumentException("An action ID is required.", nameof(actionId));
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            _factories[actionId] = factory;
        }

        public bool TryCreate(string actionId, out IDialogueAction action)
        {
            if (_factories.TryGetValue(actionId ?? string.Empty, out var factory))
            {
                action = factory();
                return action != null;
            }

            action = null;
            return false;
        }
    }

    public sealed class DialogueConditionRegistry
    {
        private readonly Dictionary<string, Func<IDialogueCondition>> _factories =
            new Dictionary<string, Func<IDialogueCondition>>(StringComparer.Ordinal);

        public void Register(string conditionId, Func<IDialogueCondition> factory)
        {
            if (string.IsNullOrWhiteSpace(conditionId))
            {
                throw new ArgumentException("A condition ID is required.", nameof(conditionId));
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            _factories[conditionId] = factory;
        }

        public bool TryCreate(string conditionId, out IDialogueCondition condition)
        {
            if (_factories.TryGetValue(conditionId ?? string.Empty, out var factory))
            {
                condition = factory();
                return condition != null;
            }

            condition = null;
            return false;
        }
    }

    public sealed class DialogueGraphResolver : IDialogueGraphResolver
    {
        private readonly Dictionary<GraphId, Compilation.CompiledDialogueGraph> _graphs =
            new Dictionary<GraphId, Compilation.CompiledDialogueGraph>();

        public void Register(Compilation.CompiledDialogueGraph graph)
        {
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }

            _graphs[graph.GraphId] = graph;
        }

        public bool TryResolve(GraphId graphId, out Compilation.CompiledDialogueGraph graph)
        {
            return _graphs.TryGetValue(graphId, out graph);
        }
    }
}
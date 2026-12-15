using System;
using System.Collections.Generic;
using System.Linq;

namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueStateMachine
    {
        private readonly IReadOnlyDictionary<DialogueExecutionState, DialogueExecutionState[]> _legalTransitions;

        public DialogueExecutionState State { get; private set; }

        public DialogueStateMachine()
        {
            State = DialogueExecutionState.Idle;
            _legalTransitions = CreateLegalTransitions();
        }

        private static IReadOnlyDictionary<DialogueExecutionState, DialogueExecutionState[]> CreateLegalTransitions()
        {
            return new Dictionary<DialogueExecutionState, DialogueExecutionState[]>
            {
                { DialogueExecutionState.Idle, new[] { DialogueExecutionState.EnteringNode, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.EnteringNode, new[] { DialogueExecutionState.ExecutingActions, DialogueExecutionState.PresentingLine, DialogueExecutionState.PresentingChoices, DialogueExecutionState.EvaluatingConditions, DialogueExecutionState.Advancing, DialogueExecutionState.Completed, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.ExecutingActions, new[] { DialogueExecutionState.Advancing, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.PresentingLine, new[] { DialogueExecutionState.WaitingForPlayer, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.PresentingChoices, new[] { DialogueExecutionState.WaitingForPlayer, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.WaitingForPlayer, new[] { DialogueExecutionState.Advancing, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.EvaluatingConditions, new[] { DialogueExecutionState.Advancing, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.Advancing, new[] { DialogueExecutionState.EnteringNode, DialogueExecutionState.Completed, DialogueExecutionState.Cancelled, DialogueExecutionState.Failed } },
                { DialogueExecutionState.Completed, Array.Empty<DialogueExecutionState>() },
                { DialogueExecutionState.Cancelled, Array.Empty<DialogueExecutionState>() },
                { DialogueExecutionState.Failed, Array.Empty<DialogueExecutionState>() }
            };
        }

        public bool TryTransition(DialogueExecutionState nextState, out string error)
        {
            if (_legalTransitions[State].Contains(nextState))
            {
                State = nextState;
                error = null;
                return true;
            }

            error = $"The transition from {State} to {nextState} is not valid.";
            return false;
        }
    }
}
using System.Threading;

namespace Dreamers.Dialogue.Execution
{
    public sealed class DialogueContext
    {
        public DialogueSession Session { get; }
        public IDialoguePresentation Presentation { get; }
        public DialogueActionRegistry Actions { get; }
        public DialogueConditionRegistry Conditions { get; }
        public IDialogueGraphResolver GraphResolver { get; }
        public DialogueServiceRegistry Services { get; }
        public CancellationToken CancellationToken => Session.CancellationToken;

        internal DialogueContext(
            DialogueSession session,
            IDialoguePresentation presentation,
            DialogueActionRegistry actions,
            DialogueConditionRegistry conditions,
            IDialogueGraphResolver graphResolver,
            DialogueServiceRegistry services)
        {
            Session = session;
            Presentation = presentation;
            Actions = actions;
            Conditions = conditions;
            GraphResolver = graphResolver;
            Services = services;
        }

        public bool TryTransition(DialogueExecutionState state, out string error)
        {
            return Session.TryTransition(state, out error);
        }

        public void ThrowIfCancellationRequested()
        {
            CancellationToken.ThrowIfCancellationRequested();
        }
    }
}
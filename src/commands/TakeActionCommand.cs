using Unicorn;

namespace Njord
{
    public struct TakeActionCommand : ICommand
    {
        public EntityId Action;
        public EntityId SourceEntity;
        public ActionTargets Targets;

        public void Execute(NjordGame game, PlayerID asPlayer)
        {
            ActionsSystem.ExecuteAction(game, Action, SourceEntity, asPlayer, Targets);
        }

        public void Serialize(ISerializer serializer)
        {
            Action.Serialize(serializer);
            Targets.Serialize(serializer);
        }

        public ValidationResult Validate(NjordGame game, PlayerID asPlayer)
        {
            return ActionsSystem.ValidateAction(game, Action, SourceEntity, asPlayer, Targets, false);
        }
    }
}

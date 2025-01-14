using Unicorn;

namespace Njord
{
    public class TakeActionCommand : ICommand
    {
        public EntityId Action;
        public ActionTargets Targets;

        public void Execute(NjordGame game, PlayerID asPlayer)
        {
            ActionsSystem.ExecuteAction(game, Action, asPlayer, Targets);
        }

        public void Free()
        {
            
        }

        public bool Validate(NjordGame game, PlayerID asPlayer)
        {
            return ActionsSystem.ValidateAction(game, Action, asPlayer, Targets);
        }
    }
}

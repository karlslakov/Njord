using Unicorn;

namespace Njord
{
    public struct TakeActionCommand : ICommand
    {
        public EntityId Action;
        public ActionTargets Targets;

        public void Execute(NjordGame game, PlayerID asPlayer)
        {
            ActionsSystem.ExecuteAction(game, Action, asPlayer, Targets);
        }
    }
}

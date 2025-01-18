using Unicorn;

namespace Njord
{
    public class TakeActionCommand : ICommand, IEasyInit<TakeActionCommand, (EntityId, ActionTargets)>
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

        public TakeActionCommand Init((EntityId, ActionTargets) val)
        {
            (Action, Targets) = val;
            return this;
        }

        public void Serialize(ISerializer serializer)
        {
            Action.Serialize(serializer);
            Targets.Serialize(serializer);
        }

        public bool Validate(NjordGame game, PlayerID asPlayer)
        {
            return ActionsSystem.ValidateAction(game, Action, asPlayer, Targets);
        }
    }
}

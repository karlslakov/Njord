using Unicorn;

namespace Njord
{
    public struct EndTurnCommand : ICommand
    {
        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            game.RoundEnd();
            game.RoundStart();

            game.SetDirty();
        }
    }
}

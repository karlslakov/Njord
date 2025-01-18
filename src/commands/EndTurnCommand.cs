using Unicorn;

namespace Njord
{
    public class EndTurnCommand : ICommand
    {
        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            game.RoundEnd();
            game.RoundStart();

            game.SetDirty();
        }

        public void Free()
        {
            
        }

        public void Serialize(ISerializer serializer)
        {
        }

        public bool Validate(NjordGame game, PlayerID asPlayer)
        {
            GameState gameState = GameStateSystem.GetGameState(game);
            return gameState == GameState.ActiveRound;
        }
    }
}

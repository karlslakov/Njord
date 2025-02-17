using Unicorn;

namespace Njord
{
    public struct EndTurnCommand : ICommand
    {
        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
           
        }

        public void Serialize(ISerializer serializer)
        {
        }

        public ValidationResult Validate(NjordGame game, PlayerID asPlayer)
        {
            GameState gameState = GameStateSystem.GetGameState(game);
            return gameState == GameState.ActiveRound ? ValidationResult.Success : ValidationResult.Other;
        }
    }
}

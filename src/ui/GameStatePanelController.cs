using Godot;
using Unicorn;

namespace Njord
{
    public partial class GameStatePanelController : Control
    {
        private Element _helperText;
        private Control _roundTimer;

        public override void _Ready()
        {
            Label helperText = (Label)FindChild("HelperText");
            _helperText = Element.Create<GameState>(helperText, state => helperText.Text = UpdateHelperText(state));

            _roundTimer = (Control)FindChild("RoundTimer");

            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
        }

        public void OnGameDirty(NjordGame game)
        {
            var gameState = GameStateSystem.GetGameState(game);

            bool active = gameState switch
            {
                GameState.PreGamePause => true,
                GameState.OpenBidding => true,
                GameState.FactionSelect => true,
                _ => false,
            };
            Visible = active;

            if (!Visible) return;
            _helperText.Update(gameState);
        }

        private string UpdateHelperText(GameState gameState)
        {
            switch (gameState)
            {
                case GameState.PreGamePause:
                    return "Waiting for game to begin...";
                case GameState.OpenBidding:
                    return "Bid on who gets first choice of start location and faction!";
                case GameState.FactionSelect:
                    var game = NjordGame.Pres;
                    var view = game.Registry.View<BidStateComponent>();

                    view.NextC(out _, out BidStateComponent bidStateComponent);
                    if (bidStateComponent.CurrentLeader == game.LocalPlayer)
                        return "Choose your faction!";
                    else
                        return $"{ClientGameRunner.GetPlayerName(bidStateComponent.CurrentLeader)} is choosing their faction";
                default:
                    return string.Empty;
            }
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;

            var view = NjordGame.Pres.Registry.View<GameStateComponent>();
            view.NextC(out _, out GameStateComponent gameStateComponent);

            _roundTimer.CustomMinimumSize = gameStateComponent.InitialTime < Fix64.Zero ? 
                new Vector2(Size.X, 10) : 
                new Vector2((float)(gameStateComponent.TimeRemaining / gameStateComponent.InitialTime) * Size.X, 10);
        }
    }
}

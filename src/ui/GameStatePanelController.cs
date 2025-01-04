using Godot;
using Unicorn;

namespace Njord
{
    public partial class GameStatePanelController : Control
    {
        private Label _helperText;
        private Control _roundTimer;

        public override void _Ready()
        {
            _helperText = (Label)FindChild("HelperText");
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

            _helperText.Text = gameState switch
            {
                GameState.PreGamePause => "Waiting for game to begin...",
                GameState.OpenBidding => "Bid on who gets first choice of start location and faction!",
                GameState.FactionSelect => "Choose your start location!",
                _ => ""
            };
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

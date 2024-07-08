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

            OnGameDirty(NjordGame.Instance);
            NjordGame.Instance.Dirty += OnGameDirty;
        }

        public void OnGameDirty(NjordGame game)
        {
            GameStateService gameStateService = game.Dependencies.Get<GameStateService>();
            GameState gameState = gameStateService.GetGameState();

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

            var view = NjordGame.Instance.Registry.View<GameStateComponent>();
            view.NextC(out _, out GameStateComponent gameStateComponent);

            _roundTimer.CustomMinimumSize = gameStateComponent.InitialTime < Fix64.Zero ? 
                new Vector2(Size.X, 10) : 
                new Vector2((float)(gameStateComponent.TimeRemaining / gameStateComponent.InitialTime) * Size.X, 10);
        }
    }
}

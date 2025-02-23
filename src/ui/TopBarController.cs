using Godot;
using Unicorn;

namespace Njord
{
    public partial class TopBarController : Control
    {
        private Label _playerName;
        private Label _money;
        private Label _debt;
        private Label _trades;
        private Label _actions;

        public override void _Ready()
        {
            _playerName = (Label)FindChild("PlayerName");
            _money = (Label)FindChild("Money");
            _debt = (Label)FindChild("Debt");
            _trades = (Label)FindChild("Trades");
            _actions = (Label)FindChild("Actions");

            NjordGame game = NjordGame.Pres;


            game.Dirty += OnGameDirty;
            OnGameDirty(game);
        }

        public void OnGameDirty(NjordGame game)
        {
            EntityId playerId = PlayerSystem.GetLocalPlayerEntity(game);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerId);

            _playerName.Text = ClientGameRunner.GetPlayerName(game.LocalPlayer);
            _money.Text = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Money).ToCurrencyString();
            _debt.Text = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Debt).ToCurrencyString();

            Fix64 buys = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Buys);
            Fix64 sells = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Sells);
            Fix64 maxBuys = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.MaxBuys);
            Fix64 maxSells = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.MaxSells);
            Fix64 actions = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Actions);
            Fix64 maxActions = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.MaxActions);

            _trades.Text = $"Buys: {(int)buys}/{(int)maxBuys}\nSells: {(int)sells}/{(int)maxSells}";
            _actions.Text = $"Actions: {(int)actions}/{(int)maxActions} Round: {GameStateSystem.GetRound(game)}";
        }

        public void OnEndTurnPressed()
        {
            ClientGameRunner.Instance.RunCommand(new EndTurnCommand());
        }
    }
}

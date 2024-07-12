using Godot;
using Unicorn;

namespace Njord
{
    public partial class TopBarController : Control
    {
        private Label _playerName;
        private Label _money;
        private Label _debt;


        public override void _Ready()
        {
            _playerName = (Label)FindChild("PlayerName");
            _money = (Label)FindChild("Money");
            _debt = (Label)FindChild("Debt");

            NjordGame game = NjordGame.Instance;


            game.Dirty += OnGameDirty;
            OnGameDirty(game);
        }

        public void OnGameDirty(NjordGame game)
        {
            EntityId playerId = game.Dependencies.Get<PlayerSystem>().GetPlayer(game.LocalPlayer);
            PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(playerId);

            _playerName.Text = game.StringRegistry.GetString(playerComponent.Name);
            _money.Text = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Money).ToCurrencyString();
            _debt.Text = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Debt).ToCurrencyString();
        }
    }
}

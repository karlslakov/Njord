using Godot;
using Unicorn;

namespace Njord
{
    public partial class ResourcesPanelController : Control
    {
        private Control _itemsContainer;
        private PackedScene _resourceItem;
        private Button _openCloseButton;

        private Dictionary<AssetID, ResourceItemController> _resources = new Dictionary<AssetID, ResourceItemController>();

        public override void _Ready()
        {
            _openCloseButton = (Button)FindChild("OpenCloseButton");
            _itemsContainer = (Control)FindChild("ItemsContainer");
            _resourceItem = GD.Load<PackedScene>("res://ui/resource_item.tscn");

            NjordGame game = NjordGame.Pres;
            var resources = game.Assets.FindAssetsOfType<NjordResource>().Where(x => (x.Flags & ResourceFlags.DisplayInResourcePanel) != 0).OrderBy(x => x.DisplayOrder);

            foreach (var resource in resources)
            {
                ResourceItemController resourceItem = _resourceItem.Instantiate<ResourceItemController>();
                resourceItem.Resource = resource.AssetID;
                _itemsContainer.AddChild(resourceItem);
                _resources.Add(resource.AssetID, resourceItem);
            }

            OnGameDirty(game);
            game.Dirty += OnGameDirty;
        }

        public void OnGameDirty(NjordGame game)
        {
            var gameState = GameStateSystem.GetGameState(game);

            bool active = gameState switch
            {
                GameState.PreGamePause => true,
                GameState.OpenBidding => true,
                GameState.FactionSelect => true,
                _ => true,
            };
            Visible = active;

            if (!Visible) return;
        }

        public void OnOpenClosePressed()
        {
            if (Position.X == 0)
            {
                Position = new Vector2(-Size.X, Position.Y);
                _openCloseButton.Text = ">";
            }
            else
            {
                Position = new Vector2(0, Position.Y);
                _openCloseButton.Text = "<";
            }
        }
    }
}

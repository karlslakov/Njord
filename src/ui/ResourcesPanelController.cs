using Godot;
using Unicorn;

namespace Njord
{
    public partial class ResourcesPanelController : Control
    {
        private Control _itemsContainer;
        private PackedScene _resourceItem;

        private Dictionary<StringID, ResourceItemController> _resources = new Dictionary<StringID, ResourceItemController>();

        public override void _Ready()
        {
            _itemsContainer = (Control)FindChild("ItemsContainer");
            _resourceItem = GD.Load<PackedScene>("res://ui/resource_item.tscn");

            NjordGame game = NjordGame.Instance;
            var resources = game.Assets.FindAssetsOfType<NjordResource>().Where(x => x.IsTradable).OrderBy(x => x.DisplayOrder);

            foreach (var resource in resources)
            {
                ResourceItemController resourceItem = _resourceItem.Instantiate<ResourceItemController>();
                resourceItem.Resource = resource.AssetNameID;
                _itemsContainer.AddChild(resourceItem);
                _resources.Add(resource.AssetNameID, resourceItem);
            }

            OnGameDirty(game);
            game.Dirty += OnGameDirty;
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
                _ => true,
            };
            Visible = active;

            if (!Visible) return;
        }
    }
}

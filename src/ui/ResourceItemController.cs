using Godot;
using Unicorn;

namespace Njord
{
    public partial class ResourceItemController : Control
    {
        public StringID Resource;

        private Label _resourceName;
        private Label _resourcePrice;
        private Label _resourceStash;

        public override void _Ready()
        {
            _resourceName = (Label)FindChild("ResourceName");
            _resourcePrice = (Label)FindChild("ResourcePrice");
            _resourceStash = (Label)FindChild("ResourceStash");

            OnGameDirty(NjordGame.Instance);
            NjordGame.Instance.Dirty += OnGameDirty;
        }

        public void OnGameDirty(NjordGame game)
        {
            if (!Visible) return;

            _resourceName.Text = game.Assets.GetAsset<NjordResource>(Resource).DisplayName;

            var view = game.Registry.View<ResourceStoreChildComponent>();
            while (view.NextC(out _, out var component))
            {
                if (component.Resource == Resource)
                {
                    _resourceStash.Text = component.Amount.ToOneDecimalPlaceString();
                }
            }
        }
        
    }
}

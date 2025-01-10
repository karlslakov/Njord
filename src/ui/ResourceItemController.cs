using Godot;
using Unicorn;

namespace Njord
{
    public partial class ResourceItemController : Control
    {
        public AssetID Resource;

        private Label _resourceName;
        private Label _resourcePrice;
        private Label _resourceStash;

        public override void _Ready()
        {
            _resourceName = (Label)FindChild("ResourceName");
            _resourcePrice = (Label)FindChild("ResourcePrice");
            _resourceStash = (Label)FindChild("ResourceStash");

            OnGameDirty(NjordGame.Pres);
            NjordGame.Pres.Dirty += OnGameDirty;
        }

        public void OnGameDirty(NjordGame game)
        {
            if (!Visible) return;

            _resourceName.Text = game.Assets.GetAsset<NjordResource>(Resource).DisplayName;
            EntityId localPlayer = PlayerSystem.GetLocalPlayerEntity(game);

            var stashView = game.Registry.View<ResourceStoreChildComponent>();
            while (stashView.NextC(out _, out var component))
            {
                if (component.Owner == localPlayer && component.Resource == Resource)
                {
                    _resourceStash.Text = component.Amount.ToOneDecimalPlaceString();
                }
            }

            var marketView = game.Registry.View<ResourceMarketComponent>();
            while (marketView.NextC(out _, out var component))
            {
                if (component.Resource == Resource)
                {
                    _resourcePrice.Text = component.Price.ToCurrencyString();
                }
            }
        }

        public void OnBuy5()
        {
            NjordGame.Pres.RunCommand(new BuyResourcesCommand
            {
                Amount = 5,
                Resource = Resource
            });
        }

        public void OnBuy1()
        {
            NjordGame.Pres.RunCommand(new BuyResourcesCommand
            {
                Amount = 1,
                Resource = Resource
            });
        }

        public void OnSell1()
        {
            NjordGame.Pres.RunCommand(new SellResourcesCommand
            {
                Amount = 1,
                Resource = Resource
            });
        }

        public void OnSell5()
        {
            NjordGame.Pres.RunCommand(new SellResourcesCommand
            {
                Amount = 5,
                Resource = Resource
            });
        }
        
    }
}

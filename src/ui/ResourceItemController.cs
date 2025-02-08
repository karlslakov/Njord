using Godot;
using Unicorn;

namespace Njord
{
    public partial class ResourceItemController : Control
    {
        public AssetID Resource;

        private Element _name;
        private Element _price;
        private Element _stash;

        public override void _Ready()
        {
            var resourceName = (Label)FindChild("ResourceName");
            var resourcePrice = (Label)FindChild("ResourcePrice");
            var resourceStash = (RichTextLabel)FindChild("ResourceStash");

            _stash = Element.Create<Fix64, Fix64>(resourceStash, (stash, delta) =>
            {
                UpdateStash(resourceStash, stash, delta);
            });
            _price = Element.Create<Fix64>(resourcePrice, (price) =>
            {
                resourcePrice.Text = price.ToCurrencyString();
            });
            _name = Element.Create<string>(resourceName, (name) =>
            {
                resourceName.Text = name;
            });

            OnGameDirty(NjordGame.Pres);
            NjordGame.Pres.Dirty += OnGameDirty;
        }


        private void UpdateStash(RichTextLabel label, Fix64 stash, Fix64 delta)
        {
            label.Clear();
            label.AddText(stash.ToOneDecimalPlaceString());

            if (delta > Fix64.Zero)
                label.PushColor(Colors.Green);
            else if (delta < Fix64.Zero)
                label.PushColor(Colors.Red);
            else
                label.PushColor(Colors.Gray);

            label.AddText(" (");
            if (delta >= Fix64.Zero)
                label.AddText("+");
            label.AddText(delta.ToOneDecimalPlaceString());
            label.AddText(")");
            label.Pop();
        }

        public void OnGameDirty(NjordGame game)
        {
            if (!Visible) return;

            _name.Update(game.Assets.GetAsset<NjordResource>(Resource).DisplayName);

            EntityId localPlayer = PlayerSystem.GetLocalPlayerEntity(game);

            var stashView = game.Registry.View<ResourceStoreChildComponent>();
            while (stashView.NextC(out _, out var component))
            {
                if (component.Owner == localPlayer && component.Resource == Resource)
                {
                    Fix64 income = BuildingsSystem.GetIncome(game, game.LocalPlayer, Resource);
                    Fix64 upkeep = BuildingsSystem.GetUpkeep(game, game.LocalPlayer, Resource);

                    _stash.Update(component.Amount, income - upkeep);
                }
            }

            var marketView = game.Registry.View<ResourceMarketComponent>();
            while (marketView.NextC(out _, out var component))
            {
                if (component.Resource == Resource)
                {
                    _price.Update(component.Price);
                }
            }
        }

        public void OnBuy5()
        {
            ClientGameRunner.Instance.RunCommand(new BuyResourcesCommand
            {
                Amount = 5,
                Resource = Resource
            });
        }

        public void OnBuy1()
        {
            ClientGameRunner.Instance.RunCommand(new BuyResourcesCommand
            {
                Amount = 1,
                Resource = Resource
            });
        }

        public void OnSell1()
        {
            ClientGameRunner.Instance.RunCommand(new SellResourcesCommand
            {
                Amount = 1,
                Resource = Resource
            });
        }

        public void OnSell5()
        {
            ClientGameRunner.Instance.RunCommand(new SellResourcesCommand
            {
                Amount = 5,
                Resource = Resource
            });
        }
        
    }
}

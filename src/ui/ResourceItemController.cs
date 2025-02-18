using Godot;
using System.ComponentModel;
using Unicorn;

namespace Njord
{
    public partial class ResourceItemController : Control
    {
        public AssetID Resource;

        private Element _name;
        private Element _price;
        private Element _stash;

        private bool _hasStash;

        public override void _Ready()
        {
            var resourceName = (Label)FindChild("ResourceName");
            var resourcePrice = (RichTextLabel)FindChild("ResourcePrice");
            var resourceStash = (RichTextLabel)FindChild("ResourceStash");

            _stash = Element.Create<Fix64, Fix64>(resourceStash, (stash, delta) =>
            {
                UpdateStash(resourceStash, stash, delta);
            });
            _price = Element.Create<Fix64, Fix64>(resourcePrice, (price, change) =>
            {
                UpdatePrice(resourcePrice, price, change);
            });
            _name = Element.Create<string>(resourceName, (name) =>
            {
                resourceName.Text = name;
            });

            NjordResource resource = NjordGame.Pres.Assets.GetAsset<NjordResource>(Resource);
            if ((resource.Flags & ResourceFlags.TradableByPlayer) == 0)
            {
                GetNode<Button>("Buy1").Visible = false;
                GetNode<Button>("Buy5").Visible = false;
                GetNode<Button>("Sell1").Visible = false;
                GetNode<Button>("Sell5").Visible = false;
            }

            ResourceTextures textures = NjordGame.Pres.GetService<ResourceTextures>();
            var textureRect = GetNode<TextureRect>("Icon");
            textureRect.Texture = textures.GetTexture(Resource);

            _hasStash = (resource.Flags & ResourceFlags.Stockable) != 0;

            OnGameDirty(NjordGame.Pres);
            NjordGame.Pres.Dirty += OnGameDirty;
        }

        private void UpdatePrice(RichTextLabel label, Fix64 price, Fix64 change)
        {
            label.Clear();

            label.AddText(price.ToCurrencyString());

            if (change > Fix64.Zero)
                label.PushColor(Colors.Green);
            else if (change < Fix64.Zero)
                label.PushColor(Colors.Red);
            else
                label.PushColor(Colors.Gray);

            label.AddText(" (");
            if (change >= Fix64.Zero)
                label.AddText("+");
            label.AddText((change * (Fix64)100).ToOneDecimalPlaceString());
            label.AddText("%)");
            label.Pop();
        }

        private void UpdateStash(RichTextLabel label, Fix64 stash, Fix64 delta)
        {
            label.Clear();

            if (_hasStash)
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

            _name.Update(game.GetService<PresentationStrings>().GetName(Resource));

            EntityId localPlayer = PlayerSystem.GetLocalPlayerEntity(game);

            Fix64 stash = Fix64.Zero;
            if (_hasStash)
            {
                var stashView = game.Registry.View<ResourceStoreChildComponent>();
                while (stashView.NextC(out _, out var component))
                {
                    if (component.Owner == localPlayer && component.Resource == Resource)
                    {
                        stash = component.Amount;
                        break;
                    }
                }
            }

            Fix64 income = BuildingsSystem.GetIncome(game, game.LocalPlayer, Resource);
            Fix64 upkeep = BuildingsSystem.GetUpkeep(game, game.LocalPlayer, Resource);
            _stash.Update(stash, income - upkeep);

            

            var marketView = game.Registry.View<ResourceMarketComponent>();
            while (marketView.NextC(out _, out var component))
            {
                if (component.Resource == Resource)
                {
                    _price.Update(component.Price, component.PctChange);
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

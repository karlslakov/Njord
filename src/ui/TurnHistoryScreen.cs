using Godot;
using System;
using Unicorn;

namespace Njord
{
	public partial class TurnHistoryScreen : Control
	{
        private GraphDisplay _graph;


        public override void _GuiInput(InputEvent @event)
        {
            
        }

        public override void _Ready()
		{
            _graph = (GraphDisplay)FindChild("PriceGraph");
            _graph.SetAxes("Round", "Price");

            NjordGame game = NjordGame.Pres;
            var resources = game.Assets.FindAssetsOfType<NjordResource>().Where(x => (x.Flags & ResourceFlags.DisplayInResourcePanel) != 0).OrderBy(x => x.DisplayOrder);
            var strings = game.GetService<PresentationStrings>();
			var textures = game.GetService<ResourceTextures>();
            foreach (var resource in resources)
            {
                _graph.AddToLegend(resource.AssetID.Id,
                    new GraphDisplay.LegendElement
                    {
                        Color = textures.GetColor(resource.AssetID),
                        Icon = textures.GetTexture(resource.AssetID),
                        Name = strings.GetName(resource.AssetID),
                    });
            }

            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
        }


        private Fix64 _max;

        private void OnGameDirty(NjordGame game)
        {
            _graph.Clear();

            var textures = game.GetService<ResourceTextures>();

            var view = game.Registry.View<ResourceMarketComponent>();
            while (view.NextC(out _, out var marketComponent))
            {
                var iter = game.IterateEntityList<ResourcePriceHistoryComponent>(marketComponent.PriceHistory);
                while (iter.NextC(out _, out var priceHistoryComponent))
                {
                    var price = priceHistoryComponent.Price;
                    _graph.Add(marketComponent.Resource.Id, price);
                    if (price > _max)
                        _max = price;
                }
            }

            _graph.FinishUpdating();
        }

	}
}

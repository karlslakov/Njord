using Godot;
using Unicorn;

namespace Njord
{
    public partial class GraphDisplay : Control
    {

        private ListDict<AssetID, Fix64> _prices = new ListDict<AssetID, Fix64>();
        private Fix64 _max;

        public override void _Ready()
        {
            NjordGame.Pres.Dirty += OnGameDirty;
        }

        private void OnGameDirty(NjordGame game)
        {
            _max = Fix64.MinValue;
            _prices.Clear();

            var view = game.Registry.View<ResourceMarketComponent>();
            while (view.NextC(out _, out var marketComponent))
            {
                var iter = game.IterateEntityList<ResourcePriceHistoryComponent>(marketComponent.PriceHistory);
                while (iter.NextC(out _, out var priceHistoryComponent))
                {
                    var price = priceHistoryComponent.Price;
                    _prices.Add(marketComponent.Resource, price);
                    if (price > _max)
                        _max = price;
                }
                if (_prices.ContainsKey(marketComponent.Resource))
                    _prices.Get(marketComponent.Resource).Reverse();
            }

            QueueRedraw();
        }

        public override void _Draw()
        {
            float scale = (float)_max * 1.2f;
            foreach (var kvp in _prices)
            {
                if (kvp.Value.Count == 0)
                    continue;
                float delta = 1.0f / (kvp.Value.Count - 1);

                Vector2 last = new Vector2(0, (float)kvp.Value[0] / scale);
                for (int i = 1; i < kvp.Value.Count; i++)
                {
                    Vector2 next = new Vector2(i * delta, (float)kvp.Value[i] / scale);
                    DrawLine(last * Size, next * Size, Colors.White, -1, true);
                    last = next;
                }
            }
        }
    }
}

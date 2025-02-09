using System.Text.Json;
using Unicorn;

namespace Njord
{
    [Flags]
    public enum ResourceFlags : byte
    {
        None = 0,
        Stockable = 1,
        DisplayInResourcePanel = 1 << 1,
        TradableByPlayer = 1 << 2,
        TradesImplicitly = 1 << 3,
        ResetsOnRoundEnd = 1 << 4,
        Tradable = TradesImplicitly | TradableByPlayer,
        Standard = Stockable | DisplayInResourcePanel | TradableByPlayer | TradesImplicitly,
        Resetting = Stockable | ResetsOnRoundEnd
    }

    public partial class NjordResource
    {
        public string DisplayName;
        public ResourceFlags Flags;
        public int Tier;
        public int DisplayOrder;

        public int StartPrice;
        public Fix64 Volatility;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            DisplayName = json.GetProperty("display_name").GetString();
            Flags = Enum.Parse<ResourceFlags>(json.GetProperty("flags").GetString());
            Tier = json.GetProperty("tier").GetInt32();
            DisplayOrder = json.GetProperty("display_order").GetInt32();

            if (json.TryGetProperty("start_price", out var startPriceJson))
                StartPrice = startPriceJson.GetInt32();
            if (json.TryGetProperty("volatility", out var volatilityJson))
                Volatility = (Fix64)volatilityJson.GetDecimal();
        }
    }
}

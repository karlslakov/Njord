using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class NjordResource
    {
        public string DisplayName;
        public bool IsTradable;
        public int Tier;
        public int DisplayOrder;

        public int StartPrice;
        public Fix64 Volatility;
        public bool ResetOnRoundEnd;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            DisplayName = json.GetProperty("display_name").GetString();
            IsTradable = json.GetProperty("is_tradable").GetBoolean();
            Tier = json.GetProperty("tier").GetInt32();
            DisplayOrder = json.GetProperty("display_order").GetInt32();

            if (json.TryGetProperty("start_price", out var startPriceJson))
                StartPrice = startPriceJson.GetInt32();
            if (json.TryGetProperty("volatility", out var volatilityJson))
                Volatility = (Fix64)volatilityJson.GetDecimal();
            if (json.TryGetProperty("reset_on_round_end", out var resetJson))
                ResetOnRoundEnd = resetJson.GetBoolean();
        }
    }
}

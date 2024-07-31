

using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class BuildingData
    {
        public ResourceDict Cost;
        public ResourceDict Upkeep;
        public ResourceDict Income;

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            Cost = json.GetProperty("cost").GetResourceDict(stringRegistry);
            Upkeep = json.GetProperty("upkeep").GetResourceDict(stringRegistry);
            Income = json.GetProperty("income").GetResourceDict(stringRegistry);
        }
    }
}

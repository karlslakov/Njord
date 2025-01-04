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

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            DisplayName = json.GetProperty("display_name").GetString();
            IsTradable = json.GetProperty("is_tradable").GetBoolean();
            Tier = json.GetProperty("tier").GetInt32();
            DisplayOrder = json.GetProperty("display_order").GetInt32();
        }
    }
}

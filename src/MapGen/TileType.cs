using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class TileType 
    {
        public StringID[] Tags;

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            Tags = json.GetProperty("Tags").EnumerateArray().Select(x => stringRegistry.GetId(x.GetString())).ToArray();
        }
    }
}

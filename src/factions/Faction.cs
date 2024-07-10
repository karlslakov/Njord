using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class Faction
    {
        public StringID DisplayName;
        public StringID Description;
        public StringID HQArchetpye;

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            DisplayName = json.GetProperty("display_name").GetId(stringRegistry);
            Description = json.GetProperty("description").GetId(stringRegistry);
            HQArchetpye = json.GetProperty("hq_archetype").GetId(stringRegistry);
        }
    }
}

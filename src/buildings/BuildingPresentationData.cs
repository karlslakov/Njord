using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class BuildingPresentationData
    {
        public string DisplayName;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            DisplayName = json.GetProperty("display_name").GetString();
        }
    }
}

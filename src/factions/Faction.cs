using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class Faction
    {
        public string DisplayName;
        public string Description;
        public AssetID HQArchetpye;
        public ResourceDict StartingResources;
        public AssetID StartLocationPredicate;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            DisplayName = json.GetProperty("display_name").GetString();
            Description = json.GetProperty("description").GetString();
            HQArchetpye = json.GetProperty("hq_archetype").GetAsset(deps);
            StartingResources = json.GetProperty("starting_resources").GetResourceDict(deps);
            StartLocationPredicate = json.GetProperty("start_location_predicate").GetAsset(deps);
        }
    }
}

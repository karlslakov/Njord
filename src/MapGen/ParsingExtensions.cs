

using System.Text.Json;
using Unicorn;

namespace Njord
{
    public static class ParsingExtensions
    {
        public static AssetID[] GetAssets(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return json.EnumerateArray().Select(x => deps.Assets.GetId(x.GetString())).ToArray();
        }

        public static AssetID GetAsset(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return deps.Assets.GetId(json.GetString());
        }
    }
}

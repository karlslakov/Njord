

using System.Text.Json;
using Unicorn;

namespace Njord
{
    public static class ParsingExtensions
    {
        public static TagID[] GetTags(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return json.EnumerateArray().Select(x => deps.TagRegistry.GetId(x.GetString())).ToArray();
        }

        public static TagID GetTag(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return deps.TagRegistry.GetId(json.GetString());
        }
        public static AssetID[] GetAssets(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return json.EnumerateArray().Select(x => deps.Assets.GetId(x.GetString())).ToArray();
        }

        public static AssetID GetAsset(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return deps.Assets.GetId(json.GetString());
        }

        public static TagSetID GetTagSet(this JsonElement element, ILoadtimeDependencyHolder deps)
        {
            return deps.TagRegistry.GetId(element.EnumerateArray().Select(x => deps.TagRegistry.GetId(x.GetString())));
        }
    }
}

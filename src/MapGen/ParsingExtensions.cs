

using System.Text.Json;
using Unicorn;

namespace Njord
{
    public static class ParsingExtensions
    {
        public static StringID[] GetIds(this JsonElement json, StringRegistry stringRegistry)
        {
            return json.EnumerateArray().Select(x => stringRegistry.GetId(x.GetString())).ToArray();
        }

        public static StringID GetId(this JsonElement json, StringRegistry registry)
        {
            return registry.GetId(json.GetString());
        }
    }
}

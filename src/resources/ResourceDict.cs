using System.Text.Json;
using Unicorn;

namespace Njord
{
    public unsafe class ResourceDict : Dictionary<StringID, Fix64>
    {
        public static ResourceDict FromJson(JsonElement jsonElement, StringRegistry stringRegistry)
        {
            ResourceDict dict = new ResourceDict();
            foreach (var json in jsonElement.EnumerateObject())
            {
                StringID resource = stringRegistry.GetId(json.Name);
                Fix64 amount = (Fix64)json.Value.GetDecimal();
                dict.Add(resource, amount);
            }
            return dict;
        }
    }

    public static class ResourceDictParsingExt
    {
        public static ResourceDict GetResourceDict(this JsonElement json, StringRegistry stringRegistry)
        {
            return ResourceDict.FromJson(json, stringRegistry);
        }
    }
}

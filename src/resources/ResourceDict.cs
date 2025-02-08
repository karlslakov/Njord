using System.Text.Json;
using Unicorn;

namespace Njord
{
    public unsafe class ResourceDict : Dictionary<AssetID, Fix64>, IFreeable
    {
        public static ResourceDict FromJson(JsonElement jsonElement, ILoadtimeDependencyHolder deps)
        {
            ResourceDict dict = new ResourceDict();
            foreach (var json in jsonElement.EnumerateObject())
            {
                AssetID resource = deps.Assets.GetId(json.Name);
                Fix64 amount = (Fix64)json.Value.GetDecimal();
                dict.Add(resource, amount);
            }
            return dict;
        }

        public void Free()
        {
            Clear();
        }

        public void AddResource(AssetID resource, Fix64 amount)
        {
            if (TryGetValue(resource, out var curr))
                this[resource] = curr + amount;
            else
                this[resource] = amount;
        }
    }

    public static class ResourceDictParsingExt
    {
        public static ResourceDict GetResourceDict(this JsonElement json, ILoadtimeDependencyHolder deps)
        {
            return ResourceDict.FromJson(json, deps);
        }
    }
}

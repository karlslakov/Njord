using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class PresentationStrings
    {
        private Dictionary<AssetID, string> _assetNames;
        private Dictionary<AssetID, string> _assetDescriptions;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            _assetNames = new Dictionary<AssetID, string>();
            var props = json.GetProperty("asset_names").EnumerateObject();
            foreach (var prop in props)
            {
                AssetID asset = deps.Assets.GetId(prop.Name);
                string name = prop.Value.GetString();
                _assetNames.Add(asset, name);
            }

            _assetDescriptions = new Dictionary<AssetID, string>();
            props = json.GetProperty("asset_descriptions").EnumerateObject();
            foreach (var prop in props)
            {
                AssetID asset = deps.Assets.GetId(prop.Name);
                string name = prop.Value.GetString();
                _assetDescriptions.Add(asset, name);
            }
        }

        public string GetName(AssetID asset)
        {
            if (_assetNames.TryGetValue(asset, out var name))
                return name;
            return "Unknown";
        }
        public string GetDescription(AssetID asset)
        {
            if (_assetDescriptions.TryGetValue(asset, out var desc))
                return desc;
            return "Unknown";
        }
        public bool TryGetDescription(AssetID asset, out string desc)
        {
            return _assetDescriptions.TryGetValue(asset, out desc);
        }
    }
}

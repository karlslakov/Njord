using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class BuildingIcons
    {
        private Dictionary<AssetID, Texture2D> _icons;
        private Texture2D _default;
        private Texture2D _underConstructionIcon;

        public Texture2D UnderConstructionIcon { get { return _underConstructionIcon; } }

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            string defaultTex = json.GetProperty("default").GetString();
            _default = GD.Load<Texture2D>(defaultTex);

            string underConstruction = json.GetProperty("under_construction_icon").GetString();
            _underConstructionIcon = GD.Load<Texture2D>(underConstruction);

            _icons = new Dictionary<AssetID, Texture2D>();
            var props = json.GetProperty("icons_map").EnumerateObject();
            foreach (var prop in props)
            {
                AssetID asset = deps.Assets.GetId(prop.Name);
                string texPath = prop.Value.GetString();
                Texture2D tex = GD.Load<Texture2D>(texPath);
                _icons.Add(asset, tex);
            }
        }

        public Texture2D GetIcon(AssetID building)
        {
            if (_icons.TryGetValue(building, out var icon))
                return icon;
            return _default;
        }
    }
}

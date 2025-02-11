using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class ResourceTextures
    {
        private Dictionary<AssetID, Texture2D> _textures;
        private Texture2D _default;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            string defaultTex = json.GetProperty("default").GetString();
            _default = GD.Load<Texture2D>(defaultTex);

            _textures = new Dictionary<AssetID, Texture2D>();
            var props = json.GetProperty("textures_map").EnumerateObject();
            foreach (var prop in props)
            {
                AssetID asset = deps.Assets.GetId(prop.Name);
                string texPath = prop.Value.GetString();
                Texture2D tex = GD.Load<Texture2D>(texPath);
                _textures.Add(asset, tex);
            }
        }

        public Texture2D GetTexture(AssetID resource)
        {
            if (_textures.TryGetValue(resource, out var texture))
                return texture;
            return _default;
        }
    }
}

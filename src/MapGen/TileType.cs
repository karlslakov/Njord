using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class TileType 
    {
        public TagID[] Tags;
        public Vector2I AtlasCoords;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Tags = json.GetProperty("tags").GetTags(deps);
            int x = json.GetProperty("atlas_coord_x").GetInt32();
            int y = json.GetProperty("atlas_coord_y").GetInt32();
            AtlasCoords = new Vector2I(x, y);
        }
    }
}

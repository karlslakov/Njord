using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class TileType 
    {
        public TagSet Tags;
        public Vector2I AtlasCoords;

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Tags = json.GetProperty("tags").GetTagSet(deps);
            int x = json.GetProperty("atlas_coord_x").GetInt32();
            int y = json.GetProperty("atlas_coord_y").GetInt32();
            AtlasCoords = new Vector2I(x, y);
        }
    }
}

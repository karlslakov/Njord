using Godot;
using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class TileType 
    {
        public StringID[] Tags;
        public Vector2I AtlasCoords;

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            Tags = json.GetProperty("tags").EnumerateArray().Select(x => stringRegistry.GetId(x.GetString())).ToArray();
            int x = json.GetProperty("atlas_coord_x").GetInt32();
            int y = json.GetProperty("atlas_coord_y").GetInt32();
            AtlasCoords = new Vector2I(x, y);
        }
    }
}

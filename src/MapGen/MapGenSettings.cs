using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class MapGenSettings
    {       
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int OverlayTileSizeRatio { get; private set; }
        public StringID DefaultTile { get; private set; }
        public StringID[] NoiseMaps { get; private set; }
        public StringID[] OrderedFeatureGenerators { get; private set; }

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            Width = json.GetProperty("width").GetInt32();
            Height = json.GetProperty("height").GetInt32();
            OverlayTileSizeRatio = json.GetProperty("overlay_tile_size_ratio").GetInt32();
            DefaultTile = stringRegistry.GetId(json.GetProperty("default_tile").GetString());
            NoiseMaps = json.GetProperty("noise_maps").EnumerateArray().Select(x => stringRegistry.GetId(x.GetString())).ToArray();
            OrderedFeatureGenerators = json.GetProperty("ordered_feature_generators").EnumerateArray().Select(x => stringRegistry.GetId(x.GetString())).ToArray();
        }
    }
}

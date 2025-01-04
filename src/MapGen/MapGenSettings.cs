using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class MapGenSettings
    {       
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int OverlayTileSizeRatio { get; private set; }
        public AssetID DefaultTile { get; private set; }
        public AssetID[] NoiseMaps { get; private set; }
        public AssetID[] OrderedFeatureGenerators { get; private set; }

        public override void Parse(JsonElement json, ILoadtimeDependencyHolder deps)
        {
            Width = json.GetProperty("width").GetInt32();
            Height = json.GetProperty("height").GetInt32();
            OverlayTileSizeRatio = json.GetProperty("overlay_tile_size_ratio").GetInt32();
            DefaultTile = json.GetProperty("default_tile").GetAsset(deps);
            NoiseMaps = json.GetProperty("noise_maps").GetAssets(deps);
            OrderedFeatureGenerators = json.GetProperty("ordered_feature_generators").GetAssets(deps);
        }
    }
}

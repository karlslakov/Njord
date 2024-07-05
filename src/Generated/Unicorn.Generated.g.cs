using Unicorn;
using System;
using System.Text.Json;

namespace Njord
{
    public unsafe partial struct MapPosition
    {
        public int X;
        public int Y;
        public void Serialize(ISerializer serializer)
        {
            serializer.Serialize(ref X);
            serializer.Serialize(ref Y);
        }
        public static MapPosition FromJson(JsonElement json, StringRegistry stringRegistry)
        {
            MapPosition value;
            value.X = json.GetProperty("x").GetInt32();
            value.Y = json.GetProperty("y").GetInt32();
            return value;
}
    }
    public class TileTypeAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class TileType : TileTypeAssetBase
    {
    }
    public unsafe partial struct Tile
    {
        public MapPosition Position;
        public StringID TileType;
        public StringSetID Tags;
        public StringSetID AddedTags;
        public void Serialize(ISerializer serializer)
        {
            Position.Serialize(serializer);
            TileType.Serialize(serializer);
            Tags.Serialize(serializer);
            AddedTags.Serialize(serializer);
        }
        public static Tile FromJson(JsonElement json, StringRegistry stringRegistry)
        {
            Tile value;
            value.Position = MapPosition.FromJson(json.GetProperty("position"), stringRegistry);
            value.TileType = stringRegistry.GetId(json.GetProperty("tile_type").GetString());
            value.Tags = stringRegistry.LoadId(json.GetProperty("tags"));
            value.AddedTags = stringRegistry.LoadId(json.GetProperty("added_tags"));
            return value;
}
    }
    public class MapGenSettingsAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return true; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class MapGenSettings : MapGenSettingsAssetBase
    {
    }
    public class NoiseMapAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class NoiseMap : NoiseMapAssetBase
    {
    }
    public class FeatureGeneratorAssetBase : IAsset
    {
        public StringID AssetNameID { get; set; }
        public bool IsSingleton { get { return false; } }
        public virtual void Parse(JsonElement json, StringRegistry stringRegistry)
        {
        }
    }
    public unsafe partial class FeatureGenerator : FeatureGeneratorAssetBase
    {
    }
    public static class UnicornInitializer
    {
        public static void Init()
        {
            int index = ComponentId.NumComponents;
            RegisterFactories();
        }

        private static void RegisterFactories()
        {
            AssetFactories.AddFactory("tile_type", () => new TileType());
            AssetFactories.AddFactory("map_gen_settings", () => new MapGenSettings());
            AssetFactories.AddFactory("noise_map", () => new NoiseMap());
            AssetFactories.AddFactory("feature_generator", () => new FeatureGenerator());
        }
    }
}

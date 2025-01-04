using Godot;
using System.Security.AccessControl;
using Unicorn;

namespace Njord
{
    public struct GeneratingMap
    {
        public readonly MapGenSettings Settings;
        public readonly Dictionary<AssetID, float[,]> NoiseMaps;
        public readonly WorldMap Data;
        //public readonly MapTileData TileData;
        //public readonly TileTagsDescription TileTypes;
        public readonly Random Random;
        public readonly AssetDatabase AssetDatabase;
        public readonly TagRegistry TagRegistry;
        public readonly List<River> Rivers;
        //public readonly RiverData RiverData;

        public GeneratingMap(MapGenSettings settings, Random random, ILoadtimeDependencyHolder deps)
        {
            Settings = settings;
            Random = random;
            AssetDatabase = deps.Assets;
            TagRegistry = deps.TagRegistry;
            Rivers = new List<River>();

            Tile[,] tiles = new Tile[settings.Width, settings.Height];
            TagSetID defaultTileTags = TagRegistry.GetId(AssetDatabase.GetAsset<TileType>(settings.DefaultTile).Tags);

            for (int x = 0; x < settings.Width; x++)
            {
                for (int y = 0; y < settings.Height; y++)
                {
                    tiles[x, y] = new Tile
                    {
                        TileType = settings.DefaultTile,
                        Position = new MapPosition(x, y),
                        Tags = defaultTileTags
                    };

                }
            }

            Data = new WorldMap(tiles, settings.Width, settings.Height, Rivers, deps);

            NoiseMaps = new Dictionary<AssetID, float[,]>();
            foreach (AssetID noiseMapId in settings.NoiseMaps)
            {
                NoiseMap noiseMap = AssetDatabase.GetAsset<NoiseMap>(noiseMapId);
                noiseMap.Init(random.Next(), settings.Width, settings.Height);
                float[,] noiseData = new float[settings.Width, settings.Height];
                for (int x = 0; x < settings.Width; x++)
                {
                    for (int y = 0; y < settings.Height; y++)
                    {
                        float noise = noiseMap.GetNoise(x, y);
                        noiseData[x, y] = noise;
                    }
                }
                NoiseMaps.Add(noiseMap.AssetID, noiseData);
            }
        }

        public void BakeRivers()
        {
            foreach (River river in Rivers)
            {
                foreach (MapPosition pos in river)
                {
                    AddTag(pos, MapTagConstants.RiverTag);
                }
            }
        }

        public void SetTile(MapPosition pos, AssetID tileType) => SetTile(pos.Q, pos.R, tileType);
        public void SetTile(int x, int y, AssetID tileType)
        {
            Tile tile = Data.Tiles[x, y];
            tile.TileType = tileType;
            tile.Tags = TagRegistry.Union(TagRegistry.GetId(AssetDatabase.GetAsset<TileType>(tileType).Tags), tile.AddedTags);
            Data.Tiles[x, y] = tile;
        }

        public void AddTag(MapPosition pos, TagID tag) => AddTag(pos.Q, pos.R, tag);
        public void AddTag(int x, int y, TagID tag)
        {
            Tile tile = Data.Tiles[x, y];
            tile.AddedTags = TagRegistry.Union(tile.AddedTags, tag);
            tile.Tags = TagRegistry.Union(tile.Tags, tag);
            Data.Tiles[x, y] = tile;
        }
    }
}

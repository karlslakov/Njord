using Godot;
using System.Security.AccessControl;
using Unicorn;

namespace Njord
{
    public struct GeneratingMap
    {
        public readonly MapGenSettings Settings;
        public readonly Dictionary<StringID, float[,]> NoiseMaps;
        public readonly WorldMap Data;
        //public readonly MapTileData TileData;
        //public readonly TileTagsDescription TileTypes;
        public readonly Random Random;
        public readonly AssetDatabase AssetDatabase;
        public readonly StringRegistry StringRegistry;
        public readonly List<River> Rivers;
        //public readonly RiverData RiverData;

        public GeneratingMap(MapGenSettings settings, Random random, StringRegistry stringRegistry, AssetDatabase assetDatabase)
        {
            Settings = settings;
            Random = random;
            AssetDatabase = assetDatabase;
            StringRegistry = stringRegistry;
            Rivers = new List<River>();

            Tile[,] tiles = new Tile[settings.Width, settings.Height];
            StringSetID defaultTileTags = stringRegistry.GetId(assetDatabase.GetAsset<TileType>(settings.DefaultTile).Tags);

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

            Data = new WorldMap(tiles, settings.Width, settings.Height, Rivers, stringRegistry);

            NoiseMaps = new Dictionary<StringID, float[,]>();
            foreach (StringID noiseMapId in settings.NoiseMaps)
            {
                NoiseMap noiseMap = assetDatabase.GetAsset<NoiseMap>(noiseMapId);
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
                NoiseMaps.Add(noiseMap.AssetNameID, noiseData);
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

        public void SetTile(MapPosition pos, StringID tileType) => SetTile(pos.Q, pos.R, tileType);
        public void SetTile(int x, int y, StringID tileType)
        {
            Tile tile = Data.Tiles[x, y];
            tile.TileType = tileType;
            tile.Tags = StringRegistry.Union(StringRegistry.GetId(AssetDatabase.GetAsset<TileType>(tileType).Tags), tile.AddedTags);
            Data.Tiles[x, y] = tile;
        }

        public void AddTag(MapPosition pos, StringID tag) => AddTag(pos.Q, pos.R, tag);
        public void AddTag(int x, int y, StringID tag)
        {
            Tile tile = Data.Tiles[x, y];
            tile.AddedTags = StringRegistry.Union(tile.AddedTags, tag);
            tile.Tags = StringRegistry.Union(tile.Tags, tag);
            Data.Tiles[x, y] = tile;
        }
    }
}

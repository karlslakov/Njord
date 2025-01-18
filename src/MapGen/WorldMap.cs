using Godot;
using Unicorn;

namespace Njord
{
    public class WorldMap
    {
        public Tile[,] Tiles { get; }
        public int Width { get; }
        public int Height { get; }
        public List<River> Rivers { get; }

        private TagRegistry _tagRegistry;

        public WorldMap(Tile[,] tiles, int width, int height, List<River> rivers, ILoadtimeDependencyHolder deps)
        {
            Tiles = tiles;
            Width = width;
            Height = height;  
            Rivers = rivers;
            _tagRegistry = deps.TagRegistry;
        }

        public Tile GetTile(MapPosition pos)
        {
            return Tiles[pos.Q, pos.R];
        }
        public Tile GetTile(int x, int y)
        {
            return Tiles[x, y];
        }

        public bool IsInBounds(MapPosition pos) => IsInBounds(pos.Q, pos.R);
        public bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public bool IsWaterTile(MapPosition position) => IsWaterTile(position.Q, position.R);
        public bool IsWaterTile(int x, int y)
        {
            return IsInBounds(x, y) && HasTag(x, y, MapTagConstants.WaterTag);
        }

        public bool HasTag(MapPosition pos, TagID tag) => HasTag(pos.Q, pos.R, tag);
        public bool HasTag(int x, int y, TagID tag)
        {
            return _tagRegistry.Contains(GetTile(x, y).Tags, tag);
        }

        public MapDataSerializable GetData()
        {
            return new MapDataSerializable { Height = Height, Width = Width, Rivers = Rivers, Tiles = Tiles };
        }

        public struct MapDataSerializable : ISerializable
        {
            public int Width;
            public int Height;
            public Tile[,] Tiles;
            public List<River> Rivers;

            public void Serialize(ISerializer serializer)
            {
                if (serializer.SerializationMode == SerializationMode.Read)
                {
                    this = CreateFromSerializer(serializer);
                }
                else
                {
                    Serialize(serializer, ref this);
                }
            }

            private static MapDataSerializable CreateFromSerializer(ISerializer serializer)
            {
                int width = 0;
                serializer.Serialize(ref width);
                int height = 0;
                serializer.Serialize(ref height);

                Tile[,] tiles = new Tile[width, height];

                for (int i = 0; i < width; i++)
                {
                    for (int j = 0; j < height; j++)
                    {
                        tiles[i, j].Serialize(serializer);
                    }
                }

                int riversCount = 0;
                serializer.Serialize(ref riversCount);

                List<River> rivers = new List<River>();
                for (int i = 0; i < riversCount; i++)
                {
                    River river = new River();
                    int riverLength = 0;
                    serializer.Serialize(ref riverLength);
                    for (int j = 0; j < riverLength; j++)
                    {
                        MapPosition pos = default;
                        pos.Serialize(serializer);
                        river.Add(pos);
                    }
                }

                return new MapDataSerializable
                {
                    Tiles = tiles,
                    Width = width,
                    Height = height,
                    Rivers = rivers
                };
            }
            private static void Serialize(ISerializer serializer, ref MapDataSerializable data)
            {
                serializer.Serialize(ref data.Width);
                serializer.Serialize(ref data.Height);

                for (int i = 0; i < data.Width; i++)
                {
                    for (int j = 0; j < data.Height; j++)
                    {
                        data.Tiles[i, j].Serialize(serializer);
                    }
                }

                int riversCount = data.Rivers.Count;
                serializer.Serialize(ref riversCount);

                for (int i = 0; i < riversCount; i++)
                {
                    int riverLength = data.Rivers[i].Count;
                    serializer.Serialize(ref riverLength);
                    for (int j = 0; j < riverLength; j++)
                    {
                        data.Rivers[i][j].Serialize(serializer);
                    }
                }
            }
        }
    }
}

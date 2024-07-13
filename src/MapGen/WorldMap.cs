using Unicorn;

namespace Njord
{
    public class WorldMap
    {
        public Tile[,] Tiles { get; }
        public int Width { get; }
        public int Height { get; }
        public List<River> Rivers { get; }

        [DependencyFlag]
        private StringRegistry _stringRegistry;

        public WorldMap(Tile[,] tiles, int width, int height, List<River> rivers, StringRegistry registry)
        {
            Tiles = tiles;
            Width = width;
            Height = height;  
            Rivers = rivers;
            _stringRegistry = registry;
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

        public bool HasTag(MapPosition pos, StringID tag) => HasTag(pos.Q, pos.R, tag);
        public bool HasTag(int x, int y, StringID tag)
        {
            return _stringRegistry.Contains(GetTile(x, y).Tags, tag);
        }
    }
}

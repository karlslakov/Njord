using Godot;
using Unicorn;

namespace Njord
{
    public partial class MapRenderer : TileMap
    {
        
        public override void _Ready()
        {
            WorldMap worldMap = NjordGame.Instance.Dependencies.Get<WorldMap>();
            AssetDatabase assetDatabase = NjordGame.Instance.Dependencies.Get<AssetDatabase>();

            for (int x = 0; x < worldMap.Width; x++)
            {
                for (int y = 0; y < worldMap.Height; y++)
                {
                    TileType tileType = assetDatabase.GetAsset<TileType>(worldMap.Tiles[x, y].TileType);
                    SetCell(0, new Vector2I(x, y), 0, tileType.AtlasCoords, 0);
                }
            }
        }
    }
}

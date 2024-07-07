using Godot;
using Unicorn;
using static Godot.Control;

namespace Njord
{
    public enum TileMapLayers : int
    {
        Terrain = 0,
        GreyOverlay = 1,
        LitOverlay = 2,
        Count
    }
    public partial class MapRenderer : TileMap
    {
        private static readonly Vector2I OVERLAY_TILE_COORDS = new Vector2I(0, 0);

        private WorldMap _worldMap;
        private AssetDatabase _assetDatabase;
        private Random _random = new Random();

        public override void _Ready()
        {
            _worldMap = NjordGame.Instance.Dependencies.Get<WorldMap>();
            _assetDatabase = NjordGame.Instance.Dependencies.Get<AssetDatabase>();

            while (GetLayersCount() < (int)TileMapLayers.Count)
            {
                AddLayer(-1);
            }

            SetupTerrain();
            SetupOverlay();
            SetupRivers();

            //Camera.main.transform.position = new Vector3(_worldMap.Width * MapPosition.InnerRadius * 0.5f, _worldMap.Height * 0.5f, -10);
            //Camera.main.orthographicSize = _worldMap.Width / 4;
        }

        public void SetOverlayActive(MapPosition position, bool active)
        {
            SetCell((int)TileMapLayers.GreyOverlay, position, active ? -1 : 0, OVERLAY_TILE_COORDS, 0);
            SetCell((int)TileMapLayers.LitOverlay, position, !active ? -1 : 0, OVERLAY_TILE_COORDS, 0);
        }

        private float RandomRange(float min, float max)
        {
            return (float)_random.NextDouble() * (max - min) + min;
        }

        private void SetupRivers()
        {
            foreach (River river in _worldMap.Rivers)
            {
                Line2D line = new Line2D();
                line.BeginCapMode = Line2D.LineCapMode.Round;
                line.EndCapMode = Line2D.LineCapMode.Round;
                line.Modulate = Colors.Blue;

                Vector2[] points = new Vector2[river.Count];
                float tAlongSin = RandomRange(0.0f, 10.0f);
                float freq = RandomRange(0.8f, 1.2f);
                float dt = 0.1f;
                float amplitude = RandomRange(5f, 10f);

                for (int i = 0; i < river.Count; i++)
                {
                    Vector2 worldPos = ToGlobal(MapToLocal(new Vector2I(river[i].X, river[i].Y)));
                    points[i] = worldPos;
                }

                int len = points.Length;
                for (int i = 0; i < len; i++)
                {
                    if (_worldMap.IsWaterTile(river[i]))
                    {
                        tAlongSin = RandomRange(0.0f, 10.0f);
                        continue;
                    }
                    Vector2 lastCenter = i > 0 ? points[i - 1] : points[i];
                    Vector2 center = points[i];
                    Vector2 nextCenter = i < len - 1 ? points[i + 1] : points[i];
                    Vector2 a = (lastCenter + center) / 2;
                    Vector2 b = center;
                    Vector2 c = (center + nextCenter) / 2;

                    for (int j = 0; j < 40; j++)
                    {
                        float t = (float)j / 40;
                        Vector2 bezierPoint = Bezier3(a, b, c, t);
                        Vector2 bezierDeriv = Bezier3Prime(a, b, c, t);
                        Vector2 bezierDerivOrth = new Vector2(-bezierDeriv.Y, bezierDeriv.X).Normalized();
                        bezierPoint += amplitude * Mathf.Sin(tAlongSin * freq) * bezierDerivOrth;
                        line.AddPoint(bezierPoint);
                        tAlongSin += dt;
                    }
                }

                AddChild(line);
            }

            //riversOverlay.Texture = ImageTexture.CreateFromImage(riversImage);
            //AddChild(riversOverlay);
        }

        private void SetupOverlay()
        {
            SetLayerModulate((int)TileMapLayers.LitOverlay, Colors.OrangeRed);

            for (int x = -100; x < _worldMap.Width + 100; x++)
            {
                for (int y = -100; y < _worldMap.Height + 100; y++)
                {
                    SetCell((int)TileMapLayers.GreyOverlay, new Vector2I(x, y), 0, OVERLAY_TILE_COORDS, 0);
                }
            }
        }

        private void SetupTerrain()
        {
            TileType edgeTileType = _assetDatabase.GetAsset<TileType>(NjordGame.Instance.Dependencies.Get<StringRegistry>().GetId("tile_ocean")); // hack, obviously
            int layer = (int)TileMapLayers.Terrain;

            for (int x = -200; x < _worldMap.Width + 200; x++)
            {
                for (int y = -200; y < _worldMap.Height + 200; y++)
                {
                    Vector2I pos = new Vector2I(x, y);
                    if (x < 0 || y < 0 || x >= _worldMap.Width || y >= _worldMap.Height)
                    {
                        SetCell(layer, pos, 0, edgeTileType.AtlasCoords, 0);
                        continue;
                    }

                    TileType tileType = _assetDatabase.GetAsset<TileType>(_worldMap.Tiles[x, y].TileType);
                    SetCell(layer, pos, 0, tileType.AtlasCoords, 0);
                }
            }

        }

        private Vector2 Bezier3(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            return (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c;
        }

        private Vector2 Bezier3Prime(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            return 2 * (1 - t) * (b - a) + 2 * t * (c - b);
        }

        private Vector2 GetBezierPoint(Vector2[] points, float t)
        {
            Vector2 point = Vector2.Zero;
            int degree = points.Length - 1;
            for (int i = 0; i < points.Length; i++)
            {
                point += Binomial(degree, i) * Mathf.Pow(1 - t, degree - i) * Mathf.Pow(t, i) * points[i];
            }
            return point;
        }

        private int Binomial(int n, int k)
        {
            if (k > n) return 0;
            int result = 1;
            for (int i = 1; i <= k; i++)
            {
                result *= n - (k - i);
                result /= i;
            }
            return result;
        }
    }
}

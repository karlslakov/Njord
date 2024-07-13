using Godot;
using System.ComponentModel;
using Unicorn;

namespace Njord
{
    public partial class CircleBlob : Node2D
    {
        public override void _Draw()
        {
            DrawCircle(Vector2.Zero, 10, Colors.RebeccaPurple);
        }
    }
    public partial class CoordinatesHelper : Node2D
    {
        public MapPosition pos;
        public override void _Draw()
        {
            string s = $"({pos.Q}, {pos.R})";
            Font f = ThemeDB.FallbackFont;
            Vector2 size = f.GetStringSize(s);
            DrawString(f, -size/2, s);
        }
    }
    public enum TileMapLayers : int
    {
        Terrain = 0,
        GreyOverlay = 1,
        LitOverlay = 2,
        Count
    }
    public partial class MapPresentation : TileMap
    {
        private static readonly Vector2I OVERLAY_TILE_COORDS = new Vector2I(0, 0); 
        private static readonly float[] ZOOM_BOUNDS = new float[] { 0.35f, 2f };

        private Camera2D _camera;
        private WorldMap _worldMap;
        private AssetDatabase _assetDatabase;
        private Random _random = new Random();

        private Vector2 _lastPanPosition;
        private Vector2 _startClickPosition;
        private float _zoomSpeedMouse = 0.1f;
        private float _panSpeed = 1;
        private float _mouseDownStartTime = 0f;
        private bool _isMouseDown = false;

        private bool _clickDetected = false;

        private bool _isTileLitUp = false;
        private MapPosition _litUpTilePosition = new MapPosition();
        private Sprite2D _hoveredTileIndicator;

        public event Action<MapPosition> TileClicked;

        public override void _Ready()
        {
            _worldMap = NjordGame.Instance.Dependencies.Get<WorldMap>();
            _assetDatabase = NjordGame.Instance.Dependencies.Get<AssetDatabase>();
            _camera = GetViewport().GetCamera2D();

            _hoveredTileIndicator = new Sprite2D();
            _hoveredTileIndicator.Modulate = Colors.Orchid;
            _hoveredTileIndicator.Texture = GD.Load<Texture2D>("res://art/hoveredtile.png");
            AddChild(_hoveredTileIndicator);

            while (GetLayersCount() < (int)TileMapLayers.Count)
            {
                AddLayer(-1);
            }

            SetupTerrain();
            SetupOverlay();
            SetupRivers();

            GetViewport().GetCamera2D().Position = ToGlobal(MapToLocal(new Vector2I(_worldMap.Width / 2, _worldMap.Height / 2)));

            //Camera.main.transform.position = new Vector3(_worldMap.Width * MapPosition.InnerRadius * 0.5f, _worldMap.Height * 0.5f, -10);
            //Camera.main.orthographicSize = _worldMap.Width / 4;
        }

        public override void _UnhandledInput(InputEvent @event)
        {
            if (@event is InputEventMouseMotion motionEvent)
            {
                Vector2I mapPos = LocalToMap(ToLocal(GetGlobalMousePosition()));
                MapPosition newPosition = MapPosition.FromOffset(mapPos.X, mapPos.Y);

                if (_isTileLitUp || newPosition != _litUpTilePosition)
                {
                    _hoveredTileIndicator.Position = MapToLocal(newPosition);
                    _litUpTilePosition = newPosition;
                    /*
                    if (_isTileLitUp)
                    {
                        SetOverlayActive(_litUpTilePosition, false);
                    }

                    
                    _isTileLitUp = true;
                    SetOverlayActive(_litUpTilePosition, true);
                    */
                }

                if (_isMouseDown)
                    PanCamera(motionEvent.Position);
            }

            if (@event is InputEventMouseButton buttonEvent && buttonEvent.ButtonIndex == MouseButton.Left)
            {
                if (!_isMouseDown && buttonEvent.Pressed)
                {
                    _lastPanPosition = _startClickPosition = buttonEvent.Position;
                    _isMouseDown = true;
                    _mouseDownStartTime = Time.GetTicksMsec();
                }
                else if (_isMouseDown && !buttonEvent.Pressed)
                {
                    _isMouseDown = false;
                    
                    if (Time.GetTicksMsec() - _mouseDownStartTime <= 300 && _startClickPosition.DistanceTo(buttonEvent.Position) < 20)
                    {
                        TileClicked?.Invoke(_litUpTilePosition);
                    }
                }
            }

            float scroll = @event.GetActionStrength("mouse_wheel_up") - Input.GetActionStrength("mouse_wheel_down");
            ZoomCamera(scroll, _zoomSpeedMouse);
        }


        void PanCamera(Vector2 newPanPosition)
        {
            // Determine how much to move the camera
            Vector2 offset = (_lastPanPosition - newPanPosition);
            if (offset.LengthSquared() < 1) return;

            Vector2 move = new Vector2(offset.X * _panSpeed, offset.Y * _panSpeed);

            // Perform the movement
            _camera.Translate(move);
            //_camera.transform.Translate(move, Space.World);

            // Ensure the camera remains within bounds.
            /* Vector3 pos = TURL.GM.Camera.gameObject.transform.position;
            pos.x = Mathf.Clamp(TURL.GM.Camera.gameObject.transform.position.x, BoundsX[0], BoundsX[1]);
            pos.y = Mathf.Clamp(TURL.GM.Camera.gameObject.transform.position.y, BoundsY[0], BoundsY[1]);
            TURL.GM.Camera.gameObject.transform.position = pos;*/

            // Cache the position
            _lastPanPosition = newPanPosition;
        }

        void ModulateOverlay()
        {
            SetLayerModulate((int)TileMapLayers.GreyOverlay, new Color(Colors.White, 0.2f + (_camera.Zoom.X - ZOOM_BOUNDS[0]) / (ZOOM_BOUNDS[1] - ZOOM_BOUNDS[0])));
        }

        void ZoomCamera(float offset, float speed)
        {
            if (offset == 0)
            {
                return;
            }

            float size = Mathf.Clamp(_camera.Zoom.X + (offset * speed), ZOOM_BOUNDS[0], ZOOM_BOUNDS[1]);
            _camera.Zoom = new Vector2(size, size);
            ModulateOverlay();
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
                line.Modulate = Colors.DarkTurquoise;
                //line.Gradient = new Gradient { Colors = new Color[] { Colors.DarkTurquoise, Colors.LightBlue } };

                Vector2[] points = new Vector2[river.Count];
                float density = 40;
                float tAlongSin = RandomRange(0.0f, 10.0f);
                float freq = RandomRange(0.8f, 1.2f);
                float dt = 4.0f / density;
                float maxAmplitude = river.Count;// RandomRange(10f, 20f);
                float amplitude = 0;

                for (int i = 0; i < river.Count; i++)
                {
                    Vector2 worldPos = ToGlobal(MapToLocal(river[i]));
                    points[i] = worldPos;
                }

                int len = points.Length;
                for (int i = 0; i < len; i++)
                {
                    if (_worldMap.IsWaterTile(river[i]))
                    {
                        tAlongSin = RandomRange(0.0f, 10.0f);
                        if (line.GetPointCount() > 0)
                        {
                            AddChild(line);
                            line = new Line2D();
                            line.BeginCapMode = Line2D.LineCapMode.Round;
                            line.EndCapMode = Line2D.LineCapMode.Round;
                            line.Modulate = Colors.DarkTurquoise;
                            //line.Gradient = new Gradient { Colors = new Color[] { Colors.DarkTurquoise, Colors.LightBlue } };
                        }
                        continue;
                    }

                    Vector2 lastCenter = i > 0 ? points[i - 1] : points[i];
                    Vector2 center = points[i];
                    Vector2 nextCenter = i < len - 1 ? points[i + 1] : points[i];
                    Vector2 a = (lastCenter + center) / 2;
                    Vector2 b = center;
                    Vector2 c = (center + nextCenter) / 2;

                    for (int j = 0; j < density; j++)
                    {
                        float t = (float)j / density;
                        float progressTotal = (float)i / (float)len + t / (float)len;
                        //float amplitude = Math.Clamp(-1f + 4.0f * progressTotal, 0.0f, 1.0f) * maxAmplitude;
                        Vector2 bezierPoint = Bezier3(a, b, c, t);
                        Vector2 bezierDeriv = Bezier3Prime(a, b, c, t);
                        Vector2 bezierDerivOrth = new Vector2(-bezierDeriv.Y, bezierDeriv.X).Normalized();
                        bezierPoint += amplitude * Mathf.Sin(tAlongSin * freq) * bezierDerivOrth;
                        line.AddPoint(bezierPoint);
                        //AddChild(new CircleBlob { Position = bezierPoint });
                        tAlongSin += dt * RandomRange(0.5f, 1.5f);
                        amplitude += dt * RandomRange(0.5f, 1.5f);
                        amplitude = Math.Min(amplitude, maxAmplitude);
                    }
                }

                if (line.GetPointCount() > 0)
                    AddChild(line);
                else
                    line.QueueFree();
            }

            //riversOverlay.Texture = ImageTexture.CreateFromImage(riversImage);
            //AddChild(riversOverlay);
        }

        private void SetupOverlay()
        {
            SetLayerModulate((int)TileMapLayers.LitOverlay, Colors.OrangeRed);
            ModulateOverlay();

            for (int x = -100; x < _worldMap.Width + 100; x++)
            {
                for (int y = -100; y < _worldMap.Height + 100; y++)
                {
                    //if (_worldMap.IsInBounds(x, y) && _worldMap.Tiles[x, y].TileType != NjordGame.Instance.StringRegistry.GetId("tile_ocean"))
                    SetCell((int)TileMapLayers.GreyOverlay, new Vector2I(x, y), 0, OVERLAY_TILE_COORDS, 0);
                }
            }
        }

        private void SetupTerrain()
        {
            TileType edgeTileType = _assetDatabase.GetAsset<TileType>(NjordGame.Instance.Dependencies.Get<StringRegistry>().GetId("tile_ocean")); // hack, obviously
            int layer = (int)TileMapLayers.Terrain;

            for (int q = -200; q < _worldMap.Width + 200; q++)
            {
                for (int r = -200; r < _worldMap.Height + 200; r++)
                {
                    MapPosition pos = new MapPosition(q, r);
                    if (q < 0 || r < 0 || q >= _worldMap.Width || r >= _worldMap.Height)
                    {
                        SetCell(layer, pos, 0, edgeTileType.AtlasCoords, 0);
                        continue;
                    }

                    //AddChild(new CoordinatesHelper { Position = MapToLocal(pos), pos = pos });
                    TileType tileType = _assetDatabase.GetAsset<TileType>(_worldMap.Tiles[q, r].TileType);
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

using Godot;

namespace Njord
{
    public partial class MapScreen : Node2D
    {
        private static readonly float[] ZoomBounds = new float[] { 0.5f, 2f };

        private Camera2D _camera;
        private MapRenderer _tileMap;
        private Vector2 _lastPanPosition;
        private Vector2 _startClickPosition;
        private float _zoomSpeedMouse = 0.1f;
        private float _panSpeed = 1;
        private float _mouseDownStartTime = 0f;
        private bool _isMouseDown = false;

        private bool _clickDetected = false;

        private bool _isTileLitUp = false;
        private MapPosition _litUpTilePosition = new MapPosition();

        public override void _Ready()
        {
            _camera = GetViewport().GetCamera2D();
            _tileMap = GetNode<MapRenderer>("../../TileMap");

        }

        public override void _Process(double delta)
        {
            _clickDetected = false;
            //HandlePanningAndZooming();

            //if (UIHelpers.CursorIsOverUI())
            //    return;

            Vector2 pos = GetGlobalMousePosition();
            Vector2I mapPos = _tileMap.LocalToMap(_tileMap.ToLocal(pos));
            MapPosition newPosition = new MapPosition(mapPos.X, mapPos.Y);

            if (_isTileLitUp || newPosition != _litUpTilePosition)
            {
                if (_isTileLitUp)
                {
                    _tileMap.SetOverlayActive(_litUpTilePosition, false);
                }

                _litUpTilePosition = newPosition;
                _isTileLitUp = true;
                _tileMap.SetOverlayActive(_litUpTilePosition, true);
            }

            if (_clickDetected)
            {
               // _eventManager.Fire(new MapTileClickedEvent(newPosition));
            }
        }

        public override void _Input(InputEvent @event)
        {
            bool pressed = (Input.GetMouseButtonMask() & MouseButtonMask.Left) == MouseButtonMask.Left;
            if (@event is InputEventMouseButton buttonEvent && buttonEvent.ButtonIndex == MouseButton.Left)
            {
                if (!_isMouseDown && buttonEvent.Pressed)
                {
                    _lastPanPosition = _startClickPosition = buttonEvent.Position;
                    _isMouseDown = true;
                    _mouseDownStartTime = Time.GetTicksMsec();
                }
                else if (_isMouseDown && !pressed)
                {
                    _isMouseDown = false;
                    if (Time.GetTicksMsec() - _mouseDownStartTime <= 300f && _startClickPosition.DistanceTo(GetLocalMousePosition()) < 20)
                    {
                        _clickDetected = true;
                    }
                }
            }

            if (_isMouseDown && @event is InputEventMouseMotion motionEvent)
            {
                PanCamera(motionEvent.Position);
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

        void ZoomCamera(float offset, float speed)
        {
            if (offset == 0)
            {
                return;
            }

            float size = Mathf.Clamp(_camera.Zoom.X + (offset * speed), ZoomBounds[0], ZoomBounds[1]);
            _camera.Zoom = new Vector2(size, size);
        }
    }
}

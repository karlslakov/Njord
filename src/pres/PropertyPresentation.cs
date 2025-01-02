using Godot;
using Unicorn;

namespace Njord
{
    public partial class PropertyPresentation : Node
    {
        private Dictionary<EntityId, Sprite2D> _propertyCircles = new Dictionary<EntityId, Sprite2D>();
        private List<EntityId> _destroyedPropertyScratchpad = new List<EntityId>();

        private MapPresentation _mapPresentation;
        private Texture2D _propertyTex;

        public override void _Ready()
        {
            _propertyTex = GD.Load<Texture2D>("res://art/propertycircle.png");
            _mapPresentation = GetNode<MapPresentation>("/root/Main/TileMap");
            NjordGame.Instance.Dirty += OnGameDirty;
        }

        private void OnGameDirty(NjordGame game)
        {
            var view = game.Registry.View<OwnedPropertyComponent>();
            _destroyedPropertyScratchpad.AddRange(_propertyCircles.Keys);

            while (view.NextC(out EntityId entity, out OwnedPropertyComponent component))
            {
                if (_propertyCircles.ContainsKey(entity))
                {
                    _destroyedPropertyScratchpad.Remove(entity);
                    continue;
                }
                //_mapPresentation.SetCell((int)TileMapLayers.PlayerProperties + (int)component.Owner.Id - 1, new Vector2I(component.Position.X, component.Position.Y), 0, new Vector2I(0, 0), 0);

                MapPositionComponent positionComponent = game.Registry.GetComponent<MapPositionComponent>(entity);
                OwnedByPlayerComponent ownershipComponent = game.Registry.GetComponent<OwnedByPlayerComponent>(entity);

                Sprite2D propertySprite = new Sprite2D();
                propertySprite.Modulate = PlayerColors.GetColor(ownershipComponent.Owner);
                propertySprite.Texture = _propertyTex;
                propertySprite.Position = _mapPresentation.MapToLocal(positionComponent.Position);
                AddChild(propertySprite);
                _propertyCircles.Add(entity, propertySprite);
            }

            foreach (var destroyedBuilding in _destroyedPropertyScratchpad)
            {
                _propertyCircles[destroyedBuilding].QueueFree();
                _propertyCircles.Remove(destroyedBuilding);
            }
            _destroyedPropertyScratchpad.Clear();
        }
    }
}

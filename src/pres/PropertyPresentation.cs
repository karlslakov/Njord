using Godot;
using Unicorn;

namespace Njord
{
    public partial class PropertyPresentation : Node
    {
        private Dictionary<EntityId, Node2D> _propertyCircles = new Dictionary<EntityId, Node2D>();
        private List<EntityId> _destroyedPropertyScratchpad = new List<EntityId>();

        private MapPresentation _mapPresentation;
        private Texture2D _propertyTex;

        public override void _Ready()
        {
            _propertyTex = GD.Load<Texture2D>("res://art/propertycircle.png");
            _mapPresentation = GetNode<MapPresentation>("/root/Main/TileMap");
            NjordGame.Pres.Dirty += OnGameDirty;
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
                Color color = PlayerColors.GetColor(ownershipComponent.Owner);

                if (game.Registry.HasComponent<DepositComponent>(entity))
                {
                    color = color.Lightened(0.2f);
                    color.A *= 0.8f;
                }

                Sprite2D propertySprite = new Sprite2D();
                propertySprite.Modulate = color;
                propertySprite.Texture = _propertyTex;
                propertySprite.Position = _mapPresentation.MapToLocal(positionComponent.Position);
                AddChild(propertySprite);
                _propertyCircles.Add(entity, propertySprite);
            }           

            foreach (var destroyedProperty in _destroyedPropertyScratchpad)
            {
                _propertyCircles[destroyedProperty].QueueFree();
                _propertyCircles.Remove(destroyedProperty);
            }
            _destroyedPropertyScratchpad.Clear();
        }
    }
}

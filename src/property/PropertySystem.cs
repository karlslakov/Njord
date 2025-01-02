using Unicorn;

namespace Njord
{
    public class PropertySystem : NjordSystem
    {
        [DependencyFlag]
        private EntityRegistry _registry;

        private Dictionary<MapPosition, EntityId> _propertyMap = new Dictionary<MapPosition, EntityId>();

        public override void OnDirty(NjordGame game)
        {
            _propertyMap.Clear();

            var view = game.Registry.View<OwnedPropertyComponent, MapPositionComponent, OwnedByPlayerComponent>();
            while (view.NextC(out EntityId entity, out var _, out var positionComponent, out var ownedByPlayerComponent))
            {
                _propertyMap.Add(positionComponent.Position, entity);
            }
        }

        public PlayerID GetOwner(MapPosition pos)
        {
            if (_propertyMap.TryGetValue(pos, out var entity))
            {
                OwnedByPlayerComponent component = _registry.GetComponent<OwnedByPlayerComponent>(entity);
                return component.Owner;
            }

            return PlayerID.None;
        }
    }
}

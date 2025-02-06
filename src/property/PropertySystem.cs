using Unicorn;

namespace Njord
{
    public class PropertySystem : NjordSystem
    {
        private Dictionary<MapPosition, EntityId> _propertyMap = new Dictionary<MapPosition, EntityId>();

        public override void OnDirty(NjordGame game)
        {
            _propertyMap.Clear();

            var view = game.Registry.View<OwnedPropertyComponent, MapPositionComponent, OwnedByPlayerComponent>(exclude: ComponentSet.Create<DepositComponent>());
            while (view.NextC(out EntityId entity, out var _, out var positionComponent, out var ownedByPlayerComponent))
            {
                _propertyMap.Add(positionComponent.Position, entity);
            }
        }

        public static PlayerID GetOwner(NjordGame game, MapPosition pos)
        {
            PropertySystem propertySystem = game.GetService<PropertySystem>();
            
            if (propertySystem._propertyMap.TryGetValue(pos, out var entity))
            {
                OwnedByPlayerComponent component = game.Registry.GetComponent<OwnedByPlayerComponent>(entity);
                return component.Owner;
            }

            return PlayerID.None;
        }        
    }
}

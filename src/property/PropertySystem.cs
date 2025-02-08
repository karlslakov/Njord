using Unicorn;

namespace Njord
{
    public class PropertySystem : NjordSystem
    {
        private Dictionary<MapPosition, EntityId> _propertyMap = new Dictionary<MapPosition, EntityId>();
        private ListDict<MapPosition, EntityId> _depositsMap = new ListDict<MapPosition, EntityId>();


        public override void OnDirty(NjordGame game)
        {
            _propertyMap.Clear();
            _depositsMap.Clear();

            var view = game.Registry.View<OwnedPropertyComponent, MapPositionComponent, OwnedByPlayerComponent>();
            while (view.NextC(out EntityId entity, out var _, out var positionComponent, out var ownedByPlayerComponent))
            {
                if (game.Registry.HasComponent<DepositComponent>(entity))
                    _depositsMap.Add(positionComponent.Position, entity);
                else
                    _propertyMap.Add(positionComponent.Position, entity);
            }
        }

        public override void RoundEnd(NjordGame game)
        {
            foreach (var kvp in _depositsMap)
            {
                if (kvp.Value.Count == 1)
                {
                    DepositSucceeds(game, kvp.Value[0]);
                    continue;
                }

                int winningIndex = 0;
                int closestHQDist = int.MaxValue;

                for (int i = 0; i < kvp.Value.Count; i++)
                {
                    OwnedByPlayerComponent ownershipComp = game.Registry.GetComponent<OwnedByPlayerComponent>(kvp.Value[i]);
                    PlayerComponent player = PlayerSystem.GetPlayerComponent(game, ownershipComp.Owner);
                    int distance = MapPosition.HexDistance(kvp.Key, player.HQPosition);
                    if (distance < closestHQDist) // TODO: break ties by player order? eg. if you bid highest on first starting pos you get tiebreak prio?
                    {
                        closestHQDist = distance;
                        winningIndex = i;
                    }
                }
                for (int i = 0; i < kvp.Value.Count; i++)
                {
                    if (i == winningIndex)
                        DepositSucceeds(game, kvp.Value[i]);
                    else
                        RefundDeposit(game, kvp.Value[i]);
                }
            }
            _depositsMap.Clear();
        }

        private void DepositSucceeds(NjordGame game, EntityId entity)
        {
            DepositComponent depositComponent = game.Registry.GetComponent<DepositComponent>(entity);
            OwnedByPlayerComponent ownershipComp = game.Registry.GetComponent<OwnedByPlayerComponent>(entity);
            PlayerComponent player = PlayerSystem.GetPlayerComponent(game, ownershipComp.Owner);

            ResourceUtils.AddResource(game, player.ResourceEntity, ResourceConstants.Debt, depositComponent.MortageAmount);

            EntityId propertyEntity = game.Registry.CreateEntity();
            game.Registry.AddComponent(propertyEntity, game.Registry.GetComponent<MapPositionComponent>(entity));
            game.Registry.AddComponent(propertyEntity, ownershipComp);
            game.Registry.AddComponent<OwnedPropertyComponent>(propertyEntity);

            game.Registry.Destroy(entity);
        }

        private void RefundDeposit(NjordGame game, EntityId entity)
        {
            DepositComponent depositComponent = game.Registry.GetComponent<DepositComponent>(entity);
            OwnedByPlayerComponent ownershipComp = game.Registry.GetComponent<OwnedByPlayerComponent>(entity);
            PlayerComponent player = PlayerSystem.GetPlayerComponent(game, ownershipComp.Owner);

            ResourceUtils.AddResource(game, player.ResourceEntity, ResourceConstants.Money, depositComponent.RefundValue);
            game.Registry.Destroy(entity);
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
        public static bool HasDeposit(NjordGame game, MapPosition pos)
        {
            PropertySystem propertySystem = game.GetService<PropertySystem>();

            return propertySystem._depositsMap.ContainsKey(pos);
        }
    }
}

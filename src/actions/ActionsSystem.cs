using Unicorn;

namespace Njord
{
    public class ActionsSystem : NjordSystem
    {
        public override void SetupGame(NjordGame game)
        {
            var view = game.Registry.View<DummyEntityFlagComponent, BuildingComponent>();
            while (view.NextC(out EntityId entity, out _, out BuildingComponent buildingComponent))
            {
                EntityId actionEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent(actionEntity, new ActionComponent { });
                game.Registry.AddComponent(actionEntity, new BuildBuildingActionComponent { Building = game.Registry.GetComponent<BlueprintComponent>(entity).BlueprintID });

                if (game.Registry.HasComponent<CostComponent>(entity))
                {
                    game.Registry.AddComponent(actionEntity,
                        game.Registry.GetComponent<CostComponent>(entity)); // this will point to the same resource linked list -- that's good/correct right?
                }

                if (buildingComponent.PlacementPredicate.HasValue())
                {
                    EntityId predicateChild = game.Registry.CreateEntity();
                    game.Registry.AddComponent(predicateChild, new ActionPredicateChildComponent { Predicate = buildingComponent.PlacementPredicate });
                    game.Registry.AddComponent(actionEntity, new ActionPredicatesComponent { Head =  predicateChild });
                }
            }
        }

        public static unsafe bool ValidateAction(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            return true;
        }
        public static unsafe void ExecuteAction(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);


            if (game.Registry.HasComponent<BuildBuildingActionComponent>(actionEntity))
            {
                BuildBuilding(game, actionEntity, asPlayer, targets);
            }
           
            if (game.Registry.HasComponent<CostComponent>(actionEntity))
            {
                CostComponent costComponent = game.Registry.GetComponent<CostComponent>(actionEntity);
                ResourceUtils.RemoveResources(game, player->ResourceEntity, costComponent.ResourceEntity);
            }

            game.SetDirty();
        }

        private static unsafe void BuildBuilding(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            var actionComponent = game.Registry.GetComponent<BuildBuildingActionComponent>(actionEntity);

            EntityId buildingEntity = game.CreateEntity(actionComponent.Building);
            game.Registry.AddComponent(buildingEntity, new OwnedByPlayerComponent { Owner = asPlayer });
            game.Registry.AddComponent(buildingEntity, new MapPositionComponent { Position = targets[0] });
        }
    }
}

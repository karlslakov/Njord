using Unicorn;

namespace Njord
{
    public enum ValidationResult
    {
        Success,
        OnCooldown,
        Inactive,
        InsufficientFunds,
        MissingSource,
        OutOfActions,
        InvalidTarget,
        Other
    }

    public class ActionsSystem : NjordSystem
    {
        private Dictionary<AssetID, EntityId> _actionEntities;

        public override void SetupGame(NjordGame game)
        {
            var view = game.Registry.View<DummyEntityFlagComponent, BuildingComponent>();
            while (view.NextC(out EntityId entity, out _, out BuildingComponent buildingComponent))
            {
                EntityId actionEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent(actionEntity, new BuildBuildingActionComponent { Building = game.Registry.GetComponent<BlueprintComponent>(entity).BlueprintID });
                game.Registry.AddComponent(actionEntity, new ActionComponent { CostsAction = true });
                if (game.Registry.HasComponent<CostComponent>(entity))
                {
                    game.Registry.AddComponent(actionEntity,
                        game.Registry.GetComponent<CostComponent>(entity)); // this will point to the same resource linked list -- that's good/correct right?
                }

                EntityId predicateHead = default;
                if (buildingComponent.PlacementPredicate.HasValue())
                {
                    EntityId predicateChild = game.Registry.CreateEntity();
                    game.Registry.AddComponent(predicateChild, new ActionPredicateChildComponent { Predicate = buildingComponent.PlacementPredicate, Next = predicateHead });
                    predicateHead = predicateChild;
                }

                AssetID genericPredicate = default;
                if (game.Registry.TryGetComponent<UnlockableComponent>(entity, out var unlockableComponent))
                {
                    genericPredicate = unlockableComponent.Predicate;
                }

                if (predicateHead != default || genericPredicate != default)
                    game.Registry.AddComponent(actionEntity, new ActionPredicatesComponent { Head = predicateHead, GenericPredicate = genericPredicate });
            }

            var blueprints = game.Assets.FindAssetsOfType<EntityBlueprint>();
            foreach (var blueprint in blueprints)
            {
                if (blueprint.TryFindSchema<ActionComponentBlueprint>(out _))
                {
                    blueprint.CreateEntity(game); // any entity blueprints that have an action on them directly can be created
                }
            }
        }

        public override void Start(NjordGame game)
        {
            _actionEntities = new Dictionary<AssetID, EntityId>();

            var view = game.Registry.View<ActionComponent, BlueprintComponent>();
            while (view.NextC(out EntityId entity, out _, out BlueprintComponent blueprintComponent))
            {
                _actionEntities.Add(blueprintComponent.BlueprintID, entity);
            }
        }

        public static EntityId GetActionEntity(NjordGame game, AssetID action)
        {
            ActionsSystem actionSystem = game.GetService<ActionsSystem>();
            if (actionSystem._actionEntities.TryGetValue(action, out var entity))
                return entity;
            throw new Exception("Cannot find action entity for action " + action);
        }

        public static unsafe ValidationResult ValidateAction(NjordGame game, EntityId actionEntity, EntityId sourceEntity, PlayerID asPlayer, in ActionTargets targets, bool allowPartialTargeting = false)
        {
            ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);
            if (actionComponent.RequiresSource)
            {
                if (!game.Registry.Exists(sourceEntity))
                    return ValidationResult.MissingSource;
                if (game.Registry.HasComponent<UnderConstructionComponent>(sourceEntity))
                    return ValidationResult.Inactive;
                if (game.Registry.HasComponent<CoolingDownComponent>(sourceEntity))
                    return ValidationResult.OnCooldown;
            }

            PlayerComponent player = PlayerSystem.GetPlayerComponent(game, asPlayer);

            if (game.Registry.HasComponent<CostComponent>(actionEntity))
            {
                CostComponent costComponent = game.Registry.GetComponent<CostComponent>(actionEntity);
                if (!ResourceUtils.HasResources(game, player.ResourceEntity, costComponent.ResourceEntity, true))
                    return ValidationResult.InsufficientFunds;
            }


            if (actionComponent.CostsAction)
            {
                Fix64 actions = ResourceUtils.GetResource(game, player.ResourceEntity, ResourceConstants.Actions);
                Fix64 maxActions = ResourceUtils.GetResource(game, player.ResourceEntity, ResourceConstants.MaxActions);
                if (actions >= maxActions)
                    return ValidationResult.OutOfActions;
            }

            if (game.Registry.TryGetComponent<ActionPredicatesComponent>(actionEntity, out var predicates))
            {
                if (predicates.GenericPredicate.HasValue())
                {
                    Predicate pred = game.Assets.GetAsset<Predicate>(predicates.GenericPredicate);
                    if (!pred.Passes(game, asPlayer, default))
                        return ValidationResult.Inactive;
                }

                var iter = game.IterateEntityList<ActionPredicateChildComponent>(predicates.Head);
                int index = 0;
                while (iter.Next(out _, out var childPredicate))
                {
                    if (index >= targets.Count)
                    {
                        if (allowPartialTargeting)
                            break;
                        return ValidationResult.InvalidTarget;
                    }
                    Predicate pred = game.Assets.GetAsset<Predicate>(childPredicate->Predicate);
                    if (!pred.Passes(game, asPlayer, targets[index++]))
                        return ValidationResult.InvalidTarget;
                }
            }

            return ValidationResult.Success;
        }
        public static unsafe void ExecuteAction(NjordGame game, EntityId actionEntity, EntityId sourceEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);
            ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);

            if (game.Registry.HasComponent<BuildBuildingActionComponent>(actionEntity))
            {
                BuildBuilding(game, actionEntity, asPlayer, targets);
            }
            if (game.Registry.HasComponent<PlaceDepositActionComponent>(actionEntity))
            {
                PlaceDeposit(game, actionEntity, asPlayer, targets, *player);
            }
            if (game.Registry.TryGetComponent<GainResourcesActionComponent>(actionEntity, out var gainResourcesComp))
            {
                ResourceUtils.AddResources(game, player->ResourceEntity, gainResourcesComp.ResourceHead);
            }

            if (game.Registry.HasComponent<CostComponent>(actionEntity))
            {
                CostComponent costComponent = game.Registry.GetComponent<CostComponent>(actionEntity);
                ResourceUtils.RemoveResources(game, player->ResourceEntity, costComponent.ResourceEntity);
            }

            MarketSystem.BuyImplcits(game);

            if (actionComponent.CostsAction)
            {
                ResourceUtils.AddResource(game, player->ResourceEntity, ResourceConstants.Actions, Fix64.One);
            }
            if (actionComponent.Cooldown > 0)
            {
                game.Registry.AddComponent(sourceEntity, new CoolingDownComponent { CooldownRemaining = actionComponent.Cooldown });
            }


            game.SetDirty();
        }

        private static unsafe void BuildBuilding(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            var actionComponent = game.Registry.GetComponent<BuildBuildingActionComponent>(actionEntity);

            EntityId buildingEntity = game.CreateEntity(actionComponent.Building);
            game.Registry.AddComponent(buildingEntity, new OwnedByPlayerComponent { Owner = asPlayer });
            game.Registry.AddComponent(buildingEntity, new MapPositionComponent { Position = targets[0] });

            BuildingComponent buildingComponent = game.Registry.GetComponent<BuildingComponent>(buildingEntity);
            if (buildingComponent.ConstructionTime > 0)
            {
                game.Registry.AddComponent(buildingEntity, new UnderConstructionComponent { RoundsRemaining = buildingComponent.ConstructionTime });
            }
        }

        private static unsafe void PlaceDeposit(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets, PlayerComponent playerComponent)
        {
            var actionComponent = game.Registry.GetComponent<PlaceDepositActionComponent>(actionEntity);

            var iter = targets[0].Position.GetWithinRadius(actionComponent.Radius);
            while (iter.Next(out var pos))
            {
                if (PropertySystem.GetOwner(game, pos) != PlayerID.None)
                    continue;
                if (PropertySystem.HasDeposit(game, pos))
                    continue;

                EntityId depositEntity = game.Registry.CreateEntity();
                game.Registry.AddComponent(depositEntity, new OwnedByPlayerComponent { Owner = asPlayer });
                game.Registry.AddComponent(depositEntity, new MapPositionComponent { Position = pos });
                game.Registry.AddComponent(depositEntity, new OwnedPropertyComponent { });
                game.Registry.AddComponent(depositEntity, new DepositComponent { RefundValue = actionComponent.CostPerTile });

                ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, actionComponent.CostPerTile);
            }

        }
    }
}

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

        public override unsafe void RoundEnd(NjordGame game)
        {
            // a few assumptions made here : 
            // - source entities are always owned by the player who used them to cast the action
            // - inverted cd actions have no targets
            var coolingDownView = game.Registry.View<CoolingDownComponent, OwnedByPlayerComponent>();
            while (coolingDownView.Next(out EntityId entity, out var coolingDownComponent, out var ownershipComponent))
            {
                coolingDownComponent->CooldownRemaining--;
                if (coolingDownComponent->CooldownRemaining <= 0)
                {
                    if (coolingDownComponent->IsInverted)
                        ExecuteWithoutCosts(game, coolingDownComponent->ActionToExecute, entity, ownershipComponent->Owner, default);
                    game.Registry.RemoveComponent<CoolingDownComponent>(entity);
                }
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
                if (!ResourceUtils.HasOrCanBuyResources(game, player.ResourceEntity, costComponent.ResourceEntity))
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
            if (!PayCosts(game, actionEntity, sourceEntity, asPlayer, targets))
                return;

            ExecuteWithoutCosts(game, actionEntity, sourceEntity, asPlayer, targets);

            game.SetDirty();
        }

        public static unsafe bool PayCosts(NjordGame game, EntityId actionEntity, EntityId sourceEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);

            if (game.Registry.HasComponent<CostComponent>(actionEntity))
            {
                CostComponent costComponent = game.Registry.GetComponent<CostComponent>(actionEntity);
                ResourceUtils.RemoveOrBuyResources(game, player->ResourceEntity, costComponent.ResourceEntity);
            }

            MarketSystem.BuyImplcits(game);

            if (actionComponent.CostsAction)
            {
                ResourceUtils.AddResource(game, player->ResourceEntity, ResourceConstants.Actions, Fix64.One);
            }
            int cd = GetCooldown(game, actionEntity, sourceEntity, asPlayer, targets);
            if (cd > 0)
            {
                game.Registry.AddComponent(sourceEntity, new CoolingDownComponent
                {
                    CooldownRemaining = cd,
                    IsInverted = actionComponent.CooldownInverted,
                    ActionToExecute = actionEntity
                });
                
                if (actionComponent.CooldownInverted)
                {
                    game.SetDirty();
                    return false;
                }
            }

            game.SetDirty();
            return true;
        }

        public static unsafe void ExecuteWithoutCosts(NjordGame game, EntityId actionEntity, EntityId sourceEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);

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
            if (game.Registry.HasComponent<CreateEntityActionComponent>(actionEntity))
            {
                CreateEntity(game, actionEntity, asPlayer, targets);
            }
            if (game.Registry.HasComponent<CreateModifierActionComponent>(actionEntity))
            {
                CreateModifier(game, actionEntity, asPlayer, targets);
            }

            game.SetDirty();
        }

        public static int GetCooldown(NjordGame game, EntityId actionEntity, EntityId sourceEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);
            return actionComponent.Cooldown;
        }

        private static unsafe void BuildBuilding(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            var actionComponent = game.Registry.GetComponent<BuildBuildingActionComponent>(actionEntity);

            EntityId buildingEntity = game.CreateEntity(actionComponent.Building);
            game.Registry.AddComponent(buildingEntity, new OwnedByPlayerComponent { Owner = asPlayer });
            game.Registry.AddComponent(buildingEntity, new MapPositionComponent { Position = targets[0] });

            int constructionTime = BuildingsSystem.GetConstructionTime(game, actionComponent.Building, targets[0], asPlayer);
            if (constructionTime > 0)
            {
                game.Registry.AddComponent(buildingEntity, new UnderConstructionComponent { RoundsRemaining = constructionTime });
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

        private static unsafe void CreateEntity(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            var actionComponent = game.Registry.GetComponent<CreateEntityActionComponent>(actionEntity);

            EntityId createdEntity = game.CreateEntity(actionComponent.EntityBlueprint);
            game.Registry.AddComponent(createdEntity, new OwnedByPlayerComponent { Owner = asPlayer });
            //game.Registry.AddComponent(buildingEntity, new MapPositionComponent { Position = targets[0] });
        }

        private static unsafe void CreateModifier(NjordGame game, EntityId actionEntity, PlayerID asPlayer, in ActionTargets targets)
        {
            var actionComponent = game.Registry.GetComponent<CreateModifierActionComponent>(actionEntity);

            EntityId createdEntity = game.CreateEntity(actionComponent.ModifierEntity);

            if (actionComponent.FilterByOwner)
                game.Registry.AddComponent(createdEntity, new FilterByPlayerComponent { Player = asPlayer });

        }
    }
}

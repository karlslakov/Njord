using Unicorn;

namespace Njord
{
    public class BuildingsSystem : NjordSystem
    {
        private Dictionary<AssetID, EntityId> _dummyBuildings;
        private Dictionary<MapPosition, EntityId> _buildingMap = new Dictionary<MapPosition, EntityId>();
        private Dictionary<PlayerID, ResourceDict> _playerIncomesReal = new Dictionary<PlayerID, ResourceDict>();
        private Dictionary<PlayerID, ResourceDict> _playerUpkeepsReal = new Dictionary<PlayerID, ResourceDict>();
        private Dictionary<PlayerID, ResourceDict> _playerIncomesAll = new Dictionary<PlayerID, ResourceDict>();
        private Dictionary<PlayerID, ResourceDict> _playerUpkeepsAll = new Dictionary<PlayerID, ResourceDict>();

        public override void SetupGame(NjordGame game)
        {
            var blueprints = game.Assets.FindAssetsOfType<EntityBlueprint>();
            foreach (var blueprint in blueprints)
            {
                if (blueprint.TryFindSchema<BuildingComponentBlueprint>(out _))
                {
                    EntityId entity = blueprint.CreateEntity(game);
                    game.Registry.AddComponent<DummyEntityFlagComponent>(entity);
                }
            }
        }

        public override void Start(NjordGame game)
        {
            _dummyBuildings = new Dictionary<AssetID, EntityId>();

            var view = game.Registry.View<DummyEntityFlagComponent, BlueprintComponent>();
            while (view.NextC(out EntityId entity, out _, out BlueprintComponent blueprintComponent))
            {
                _dummyBuildings.Add(blueprintComponent.BlueprintID, entity);
            }

            var playersView = game.Registry.View<PlayerComponent>();
            while (playersView.NextC(out _, out var playerComponent))
            {
                _playerIncomesReal.Add(playerComponent.ID, Pool<ResourceDict>.Get());
                _playerUpkeepsReal.Add(playerComponent.ID, Pool<ResourceDict>.Get());
                _playerIncomesAll.Add(playerComponent.ID, Pool<ResourceDict>.Get());
                _playerUpkeepsAll.Add(playerComponent.ID, Pool<ResourceDict>.Get());
            }
        }

        public override unsafe void OnDirty(NjordGame game)
        {
            _buildingMap.Clear();

            var view = game.Registry.View<BuildingComponent, MapPositionComponent>();
            while (view.NextC(out EntityId entity, out var _, out var positionComponent))
            {
                _buildingMap.Add(positionComponent.Position, entity);
            }

            foreach (var player in _playerIncomesReal.Keys)
            {
                _playerIncomesReal[player].Clear();
                _playerUpkeepsReal[player].Clear();
                _playerIncomesAll[player].Clear();
                _playerUpkeepsAll[player].Clear();
            }

            var buildingsView = game.Registry.View<BuildingComponent, MapPositionComponent, OwnedByPlayerComponent>(exclude: ComponentSet.Create<UnderConstructionComponent>());
            while (buildingsView.NextC(out EntityId entity, out var buildingComponent, out var mapPositionComponent, out var ownershipComponent))
            {
                if (game.Registry.TryGetComponent<BuildingDisabledComponent>(entity, out var disabledComponent) && disabledComponent.IsDisabledByChoice)
                    continue;

                bool isDisabled = false;
                EntityId ownerEntity = PlayerSystem.GetPlayerEntity(game, ownershipComponent.Owner);
                PlayerComponent ownerPlayerComponent = game.Registry.GetComponent<PlayerComponent>(ownerEntity);
                BlueprintComponent blueprintComponent = game.Registry.GetComponent<BlueprintComponent>(entity);

                if (game.Registry.HasComponent<UpkeepComponent>(entity))
                {
                    using (Pool<ResourceDict>.Use(out var upkeep))
                    {
                        AccumulateResourcesWithMods<UpkeepComponent, UpkeepModfierComponent, UpkeepModifierByResourceComponent>(game, entity, mapPositionComponent.Position, ownershipComponent.Owner, upkeep);

                        if (!ResourceUtils.HasResources(game, ownerPlayerComponent.ResourceEntity, upkeep, true)) // TODO: this is not accumulating properly -- eg. 2 lumber mills, you have coal for 1 but not 2 -- which one gets disabled?
                        {
                            game.Registry.AddComponent(entity, new BuildingDisabledComponent { IsDisabledByChoice = false });
                            isDisabled = true;
                        }

                        foreach (var kvp in upkeep)
                        {
                            _playerUpkeepsAll[ownershipComponent.Owner].AddResource(kvp.Key, kvp.Value);
                            if (!isDisabled)
                                _playerUpkeepsReal[ownershipComponent.Owner].AddResource(kvp.Key, kvp.Value);
                        }
                    }
                }

                if (game.Registry.HasComponent<IncomeComponent>(entity))
                {
                    using (Pool<ResourceDict>.Use(out var income))
                    {
                        ResourceUtils.AccumulateResources<IncomeComponent>(game, entity, income);
                        if (game.Registry.HasComponent<EconomyOfScaleComponent>(entity))
                        {
                            ApplyEconomyOfScaleBonus(game, this, mapPositionComponent.Position, ownershipComponent.Owner, blueprintComponent.BlueprintID, income);
                        }
                        ApplyModifiers<IncomeModifierComponent, IncomeModifierByResourceComponent>(game, entity, mapPositionComponent.Position, ownershipComponent.Owner, income);

                        foreach (var kvp in income)
                        {
                            _playerIncomesAll[ownershipComponent.Owner].AddResource(kvp.Key, kvp.Value);
                            if (!isDisabled)
                                _playerIncomesReal[ownershipComponent.Owner].AddResource(kvp.Key, kvp.Value);
                        }
                    }
                }
            }
        }

        public override unsafe void RoundEnd(NjordGame game)
        {
            var resetResouresView = game.Registry.View<ResetOnRoundEndComponent, ResourceStoreChildComponent>();
            while (resetResouresView.Next(out EntityId entity, out _, out var component))
            {
                component->Amount = Fix64.Zero;
            }

            foreach (var kvp in _playerIncomesReal)
            {
                var player = PlayerSystem.GetPlayerComponent(game, kvp.Key);
                ResourceUtils.RemoveResources(game, player.ResourceEntity, _playerUpkeepsReal[kvp.Key]);
                ResourceUtils.AddResources(game, player.ResourceEntity, kvp.Value);
            }

            var implicitTradesView = game.Registry.View<TradesImplicitlyComponent, ResourceStoreChildComponent>();
            while (implicitTradesView.Next(out EntityId entity, out _, out var component))
            {
                if (component->Amount == Fix64.Zero)
                    continue;

                Fix64 cost = default;
                PlayerComponent playerComponent = game.Registry.GetComponent<PlayerComponent>(component->Owner);

                if (component->Amount < Fix64.Zero)
                {
                    cost = MarketSystem.Buy(game, component->Resource, -(int)component->Amount);
                    Fix64 availableMoney = ResourceUtils.GetResource(game, playerComponent.ResourceEntity, ResourceConstants.Money);
                    Fix64 cash = Fix64.Min(cost, availableMoney);
                    Fix64 debt = cost - cash;
                    if (cash > Fix64.Zero)
                        ResourceUtils.RemoveResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, cash);
                    if (debt > Fix64.Zero)
                        ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Debt, debt);
                }
                else
                {
                    cost = MarketSystem.Sell(game, component->Resource, (int)component->Amount);
                    ResourceUtils.AddResource(game, playerComponent.ResourceEntity, ResourceConstants.Money, cost);
                }

                component->Amount = Fix64.Zero;
            }

            var underConstructionView = game.Registry.View<UnderConstructionComponent>();
            while (underConstructionView.Next(out EntityId entity, out var constructionComponent))
            { 
                constructionComponent->RoundsRemaining--;
                if (constructionComponent->RoundsRemaining <= 0)
                    game.Registry.RemoveComponent<UnderConstructionComponent>(entity);
            }
        }

        public static EntityId GetBuilding(NjordGame game, MapPosition pos)
        {
            BuildingsSystem buildingSystem = game.GetService<BuildingsSystem>();

            if (buildingSystem._buildingMap.TryGetValue(pos, out var entity))
            {
                return entity;
            }

            return EntityId.None;
        }

        public static OccupationFlags GetOccupation(NjordGame game, PlayerID player, MapPosition pos)
        {
            EntityId buildingEntity = GetBuilding(game, pos);
            if (buildingEntity == EntityId.None)
                return OccupationFlags.Empty;
            OwnedByPlayerComponent ownershipComponent = game.Registry.GetComponent<OwnedByPlayerComponent>(buildingEntity);
            if (ownershipComponent.Owner == player)
                return OccupationFlags.Allied;

            return OccupationFlags.Enemy;
        }

        public static Fix64 GetIncome(NjordGame game, PlayerID player, AssetID resource)
        {
            BuildingsSystem buildingSystem = game.GetService<BuildingsSystem>();

            if (buildingSystem._playerIncomesAll.TryGetValue(player, out var incomeDict))
            {
                if (incomeDict.TryGetValue(resource, out var income))
                    return income;
            }

            return Fix64.Zero;
        }
        public static Fix64 GetUpkeep(NjordGame game, PlayerID player, AssetID resource)
        {
            BuildingsSystem buildingSystem = game.GetService<BuildingsSystem>();

            if (buildingSystem._playerUpkeepsAll.TryGetValue(player, out var upkeepDict))
            {
                if (upkeepDict.TryGetValue(resource, out var upkeep))
                    return upkeep;
            }

            return Fix64.Zero;
        }


        private static void ApplyModifiers<TGlobalMods, TPerResourceMods>(NjordGame game, EntityId entity, MapPosition position, PlayerID player, ResourceDict resources)
            where TGlobalMods : unmanaged, IModificationComponent
            where TPerResourceMods : unmanaged, IPerResourceModificationComponent
        {
            using (Pool<PerResourceMods>.Use(out var perResourceMods))
            {
                var query = game.QueryMods().ByPlayer(player).ByPosition(position);

                query.AggregateByResource<TPerResourceMods>(perResourceMods);

                foreach (var kvp in perResourceMods)
                {
                    resources[kvp.Key] = kvp.Value.AddMod;
                }

                Modifiers globalMods = query.Aggregate<TGlobalMods>(); // don't care about a "global additive" +1 to every resource? too insane

                using (Pool<List<AssetID>>.Use(out var keys))
                {
                    keys.AddRange(resources.Keys);
                    foreach (var key in keys)
                    {
                        Fix64 val = resources[key];

                        if (!perResourceMods.TryGetValue(key, out Modifiers mods))
                        {
                            resources[key] = val * globalMods.MulMod;
                            continue;
                        }

                        // global mods and per resource mod stack additively or multiplicatively?
                        resources[key] = val * (mods.MulMod * globalMods.MulMod); // add mods were done earlier
                    }
                }
            }
        }
        private static void AccumulateResourcesWithMods<TBase, TGlobalMods, TPerResourceMods>(NjordGame game, EntityId entity, MapPosition position, PlayerID player, ResourceDict accumulateTo)
            where TBase : unmanaged, IHaveResourcesComponent
            where TGlobalMods : unmanaged, IModificationComponent
            where TPerResourceMods : unmanaged, IPerResourceModificationComponent
        {
            if (!game.Registry.HasComponent<TBase>(entity))
                return;

            ResourceUtils.AccumulateResources<TBase>(game, entity, accumulateTo);
            ApplyModifiers<TGlobalMods, TPerResourceMods>(game, entity, position, player, accumulateTo);
        }

        private static void ApplyEconomyOfScaleBonus(NjordGame game, BuildingsSystem buildingSystem, MapPosition position, PlayerID player, AssetID building, ResourceDict resources)
        {
            var posIter = position.GetNeighbours();
            int neighbourCount = 0;
            while (posIter.Next(out var neighbour))
            {
                if (buildingSystem._buildingMap.TryGetValue(neighbour, out EntityId neighbourBuilding))
                {
                    BlueprintComponent blueprint = game.Registry.GetComponent<BlueprintComponent>(neighbourBuilding);
                    OwnedByPlayerComponent ownershipComp = game.Registry.GetComponent<OwnedByPlayerComponent>(neighbourBuilding);
                    if (blueprint.BlueprintID == building && ownershipComp.Owner == player)
                        neighbourCount++;
                }
            }

            Fix64 bonus = Fix64.One + (Fix64)neighbourCount / (Fix64)5; // todo: data drive
            using (Pool<List<AssetID>>.Use(out var keys))
            {
                keys.AddRange(resources.Keys);
                foreach (var key in keys)
                {
                    resources[key] *= bonus;
                }
            }
        }

        public static void ProjectIncomeUpkeep(NjordGame game, AssetID building, MapPosition position, PlayerID player, ResourceDict outIncome, ResourceDict outUpkeep)
        {
            BuildingsSystem buildingSystem = game.GetService<BuildingsSystem>();
            EntityId buildingEntity = buildingSystem._dummyBuildings[building];

            if (game.Registry.HasComponent<IncomeComponent>(buildingEntity))
            {
                ResourceUtils.AccumulateResources<IncomeComponent>(game, buildingEntity, outIncome);
                if (game.Registry.HasComponent<EconomyOfScaleComponent>(buildingEntity))
                {
                    ApplyEconomyOfScaleBonus(game, buildingSystem, position, player, building, outIncome);
                }
                ApplyModifiers<IncomeModifierComponent, IncomeModifierByResourceComponent>(game, buildingEntity, position, player, outIncome);
            }

            if (game.Registry.HasComponent<UpkeepComponent>(buildingEntity))
            {
                AccumulateResourcesWithMods<UpkeepComponent, UpkeepModfierComponent, UpkeepModifierByResourceComponent>(game, buildingEntity, position, player, outUpkeep);
            }
        }

        public static int GetConstructionTime(NjordGame game, AssetID building, MapPosition position, PlayerID player)
        {
            BuildingsSystem buildingSystem = game.GetService<BuildingsSystem>();
            EntityId buildingEntity = buildingSystem._dummyBuildings[building];
            BuildingComponent buildingComponent = game.Registry.GetComponent<BuildingComponent>(buildingEntity);
            return buildingComponent.ConstructionTime;
        }
    }
}

using Microsoft.Win32;
using System;
using Unicorn;

namespace Njord
{
    public class AuctionSystem : NjordSystem
    {

        public unsafe override void Tick(NjordGame game)
        {
            var view = game.Registry.View<BidStateComponent>();
            
            bool bidTimeout = false;
            while (view.Next(out EntityId bidEntity, out BidStateComponent* bidStateComponent))
            {
                bidStateComponent->RemainingTime -= game.DeltaTime;

                if (bidStateComponent->RemainingTime <= Fix64.Zero)
                {
                    bidTimeout = true;
                    break;
                }
            }

            if (!bidTimeout)
                return;

            var gameStateView = game.Registry.View<GameStateComponent>();
            gameStateView.Next(out _, out var gameStateComponent);

            switch (gameStateComponent->State)
            {
                case GameState.OpenBidding:
                    gameStateComponent->State = GameState.FactionSelect;
                    gameStateComponent->InitialTime = gameStateComponent->TimeRemaining = game.Settings.FactionSelectTime;
                    game.SetDirty(); 
                    break;
            }
        }
        /*
        private int _numPlayers;
        private int _biddingTimeTicks;
        private int _choosingTimeTicks;

        public override void OnSetup()
        {
            _eventManager.RegisterInternalListener<CommandExecutedEvent<PlaceHQCommand>>(HandlePlaceHQCommand);
            _eventManager.RegisterInternalListener<CommandExecutedEvent<PlaceOpenBidCommand>>(HandlePlaceOpenBidCommand);
        }

        public override void PostSetup()
        {
            _numPlayers = _gameSettings.GetInt(GameSettings.NumPlayers);
            _biddingTimeTicks = (int)(_gameSettings.GetFixed64(GameSettings.OpenBiddingTime) * (Fix64)TimeService.TicksPerSecond);
            _choosingTimeTicks = (int)(_gameSettings.GetFixed64(GameSettings.ChooseStartTime) * (Fix64)TimeService.TicksPerSecond);
            int preGamePauseTime = (int)(_gameSettings.GetFixed64(GameSettings.PreGamePauseTime) * (Fix64)TimeService.TicksPerSecond);

            _biddingStateEntity = _entityFactoryService.CreateEmptySynced();
            BidStateComponent bidStateComponent = _biddingStateEntity.AddComponent<BidStateComponent>();
            bidStateComponent.HighestBidderPlayerId = -1;
            bidStateComponent.CurrentBid = Fix64.Zero;
            bidStateComponent.StartingTicks = bidStateComponent.RemainingTicks = preGamePauseTime;
        }
        public override void Tick(ref Checksum checksum)
        {
            if (_gameStateService.GameState == GameState.PreGamePause)
            {
                TickPreGamePause(ref checksum);
                return;
            }
            if (_gameStateService.GameState == GameState.OpenBidding)
            {
                TickOpenBidding(ref checksum);
                return;
            }
            if (_gameStateService.GameState == GameState.ChooseStart)
            {
                TickChooseStart(ref checksum);
                return;
            }

        }

        private void TickPreGamePause(ref Checksum checksum)
        {
            BidStateComponent bidStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
            bidStateComponent.RemainingTicks--;

            ComponentSyncSystem.SyncComponent<BidStateComponent>(_biddingStateEntity);

            checksum.Touch(bidStateComponent.RemainingTicks);
            if (bidStateComponent.RemainingTicks <= 0)
            {
                BeginBidding();
            }
        }

        private void TickOpenBidding(ref Checksum checksum)
        {
            BidStateComponent bidStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
            bidStateComponent.RemainingTicks--;
            ComponentSyncSystem.SyncComponent<BidStateComponent>(_biddingStateEntity);

            checksum.Touch(bidStateComponent.RemainingTicks);
            if (bidStateComponent.RemainingTicks <= 0)
            {
                bidStateComponent.RemainingTicks = _choosingTimeTicks;
                bidStateComponent.StartingTicks = _choosingTimeTicks;

                Entity<Sim> playerEntity = _playerService.GetPlayer(bidStateComponent.HighestBidderPlayerId);

                InventoryComponent inventoryComponent = playerEntity.GetComponent<InventoryComponent>();
                InventoryHelpers<Sim>.AddResource(inventoryComponent.Inventory, _resourcesService.DebtResourceID, bidStateComponent.CurrentBid);
                ComponentSyncSystem.SyncComponent<InventoryComponent>(playerEntity);
                _gameStateService.ChangeGameState(GameState.ChooseStart);
            }
        }
        private void TickChooseStart(ref Checksum checksum)
        {
            BidStateComponent bidStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
            bidStateComponent.RemainingTicks--;
            ComponentSyncSystem.SyncComponent<BidStateComponent>(_biddingStateEntity);

            checksum.Touch(bidStateComponent.RemainingTicks);
            if (bidStateComponent.RemainingTicks <= 0)
            {
                BeginBidding();
            }
        }

        private int GetPlayerNotYetStarted()
        {
            int id = -1;
            _registry.Query().AllOf<PlayerComponent>().View(entity =>
            {
                PlayerComponent playerComponent = entity.GetComponent<PlayerComponent>();
                if (playerComponent.HQPosition == PlayerComponent.InvalidHQPosition)
                    id = playerComponent.Id;
            });
            return id;
        }

        private void BeginBidding()
        {
            int numPlayersChosen = _registry.Count<HQComponent>();

            if (numPlayersChosen < _numPlayers - 1)
            {
                BidStateComponent bidStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
                bidStateComponent.HighestBidderPlayerId = GetPlayerNotYetStarted();
                bidStateComponent.CurrentBid = Fix64.Zero;
                bidStateComponent.RemainingTicks = _biddingTimeTicks;
                bidStateComponent.StartingTicks = _biddingTimeTicks;
                ComponentSyncSystem.SyncComponent<BidStateComponent>(_biddingStateEntity);
                _gameStateService.ChangeGameState(GameState.OpenBidding);
                return;
            }

            if (numPlayersChosen == _numPlayers - 1)
            {
                BidStateComponent bidStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
                bidStateComponent.HighestBidderPlayerId = GetPlayerNotYetStarted();
                bidStateComponent.CurrentBid = Fix64.Zero;
                bidStateComponent.RemainingTicks = _choosingTimeTicks;
                bidStateComponent.StartingTicks = _choosingTimeTicks;
                ComponentSyncSystem.SyncComponent<BidStateComponent>(_biddingStateEntity);
                _gameStateService.ChangeGameState(GameState.ChooseStart);
                return;
            }

            _gameStateService.ChangeGameState(GameState.RegularPlay);
        }

        private void HandlePlaceHQCommand(CommandExecutedEvent<PlaceHQCommand> e)
        {
            CommandUtils.ValidateGameState(_gameStateService.GameState, GameState.ChooseStart, "Place HQ");

            BidStateComponent biddingStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
            if (biddingStateComponent.HighestBidderPlayerId != e.ExecutingPlayerId)
            {
                // todo sim command validation
                SphinxLogging.Error($"Got place hq from {e.ExecutingPlayerId} when highest bidding player is {biddingStateComponent.HighestBidderPlayerId}");
                return;
            }

            Entity<Sim> factionEntity = _singletonService.FindSingleton(e.Command.Faction);
            FactionAttributes factionAttributes = factionEntity.GetComponent<FactionAttributes>();

            ID<PredicateID> predicate = default;
            if (factionAttributes.PlacementPredicateOverride.IsValid())
                predicate = factionAttributes.PlacementPredicateOverride;
            else
                predicate = _gameStartDataService.DefaultPlacementPredicate;

            if (!_predicateService.Passes(predicate, e.Command.MapPosition, e.ExecutingPlayerId))
            {
                // todo fail event + succeed event
                return;
            }

            Entity<Sim> playerEntity = _playerService.GetPlayer(e.ExecutingPlayerId);
            PlayerComponent playerComponent = playerEntity.GetComponent<PlayerComponent>();
            playerComponent.HQPosition = e.Command.MapPosition;
            ComponentSyncSystem.SyncComponent<PlayerComponent>(playerEntity);

            MapFootprint footprint = _gameStartDataService.DefaultPropertyFootprint;
            if (factionAttributes.PropertyFootprintOverride.HasValue)
                footprint = factionAttributes.PropertyFootprintOverride.Value;

            footprint.ForEachWhile(e.Command.MapPosition, (position) =>
            {
                _eventManager.Fire(new ChangePropertyOwnershipEvent(position, e.ExecutingPlayerId));
                return true;
            });

            ID<StringID> hqArchetype = _gameStartDataService.BaseHQArchetype;
            if (factionAttributes.HQArchetypeOverride.IsValid())
            {
                hqArchetype = factionAttributes.HQArchetypeOverride;
            }

            Entity<Sim> hqEntity = _entityFactoryService.CreateFromArchetypeSynced(hqArchetype);
            hqEntity.AddComponent<HQComponent>();
            hqEntity.AddComponent<OwnedByPlayerComponent>().Init(e.ExecutingPlayerId);
            hqEntity.AddComponent<MapPositionComponent>().Init(e.Command.MapPosition);

            _eventManager.Fire(new HQPlacedEvent(e.Command.MapPosition, e.ExecutingPlayerId));

            Entity<Sim> startingResourceIncomeEntity = _entityFactoryService.CreateEmpty();
            startingResourceIncomeEntity.AddComponent<OwnedByPlayerComponent>().Init(e.ExecutingPlayerId);
            PersistentIncomeSourceComponent incomeSourceComponent = startingResourceIncomeEntity.AddComponent<PersistentIncomeSourceComponent>();

            ResourceDictionary startingResources = _gameStartDataService.BaseStartingResources;
            if (factionAttributes.StartingResourcesOverride.HasValue())
            {
                startingResources = factionAttributes.StartingResourcesOverride.Get(_singletonService);
            }

            Fix64 payoutPeriodSeconds = _gameStartDataService.StartingResourcesPayoutPeriodSeconds;
            if (factionAttributes.StartingResourcePeriodOverride.HasValue)
            {
                payoutPeriodSeconds = factionAttributes.StartingResourcePeriodOverride.Value;
            }
            startingResourceIncomeEntity.AddComponent<EntityLifetimeTimerComponent>().Init(payoutPeriodSeconds, true);
            Fix64 interval = _gameSettings.GetFixed64(GameSettings.IncomeInterval);

            foreach (var pair in startingResources)
            {
                incomeSourceComponent.ResourcesPerInterval.Add(pair.Key, (pair.Value * interval) / payoutPeriodSeconds);
            }

            InventoryComponent inventoryComponent = playerEntity.GetComponent<InventoryComponent>();
            InventoryHelpers<Sim>.AddResources(inventoryComponent.Inventory, _gameStartDataService.InstantStartingResources, Fix64.One);

            BeginBidding();
        }

        private void HandlePlaceOpenBidCommand(CommandExecutedEvent<PlaceOpenBidCommand> e)
        {
            CommandUtils.ValidateGameState(_gameStateService.GameState, GameState.OpenBidding, "Place Open Bid");

            // todo only get the setting once
            Fix64 bidIncreaseAmount = _gameSettings.GetFixed64(GameSettings.OpenBidIncreaseAmount);

            BidStateComponent bidStateComponent = _biddingStateEntity.GetComponent<BidStateComponent>();
            bidStateComponent.HighestBidderPlayerId = e.ExecutingPlayerId;
            bidStateComponent.CurrentBid += bidIncreaseAmount;
            bidStateComponent.RemainingTicks = bidStateComponent.StartingTicks;
            // no need to sync component since it will be updated in tick
        }
        */
    }
}


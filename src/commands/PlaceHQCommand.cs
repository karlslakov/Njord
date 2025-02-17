using Unicorn;

namespace Njord
{
    public struct PlaceHQCommand : ICommand
    {
        public AssetID Faction;
        public MapPosition Position;

        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            EntityId playerEntity = PlayerSystem.GetPlayerEntity(game, asPlayer);
            PlayerComponent* player = game.Registry.GetComponentPtr<PlayerComponent>(playerEntity);

            Faction faction = game.Assets.GetAsset<Faction>(Faction);

            player->HQPosition = Position;
            player->Faction = Faction;

            EntityId hqEntity = game.CreateEntity(faction.HQArchetpye);
            game.Registry.AddComponent(hqEntity, new MapPositionComponent { Position = Position });
            game.Registry.AddComponent(hqEntity, new OwnedByPlayerComponent { Owner = asPlayer });

            var neighbours = Position.GetNeighbours();
            while (neighbours.Next(out var neighbour))
            {
                EntityId property = game.Registry.CreateEntity();
                game.Registry.AddComponent(property, new OwnedPropertyComponent());
                game.Registry.AddComponent(property, new MapPositionComponent { Position = neighbour });
                game.Registry.AddComponent(property, new OwnedByPlayerComponent { Owner = asPlayer });
            }

            EntityId hqproperty = game.Registry.CreateEntity();
            game.Registry.AddComponent(hqproperty, new OwnedPropertyComponent());
            game.Registry.AddComponent(hqproperty, new MapPositionComponent { Position = Position });
            game.Registry.AddComponent(hqproperty, new OwnedByPlayerComponent { Owner = asPlayer });

            var bidStateView = game.Registry.View<BidStateComponent>();
            EntityId bidEntity = EntityId.None;
            BidStateComponent* bidStateComponent;
            bidStateView.Next(out bidEntity, out bidStateComponent);
            
            ResourceUtils.AddResources(game, player->ResourceEntity, faction.StartingResources);
            ResourceUtils.AddResource(game, player->ResourceEntity, ResourceConstants.Debt, bidStateComponent->CurrentBid);

            int numHQs = 0;
            var view = game.Registry.View<PlayerComponent>();
            PlayerID unchosenPlayer = PlayerID.None;
            while (view.Next(out _, out player))
            {
                if (player->HQPosition != new MapPosition(-1, -1))
                    numHQs++;
                else
                    unchosenPlayer = player->ID;
            }

            if (numHQs < game.Settings.NumPlayers)
            {
                bidStateComponent->CurrentBid = Fix64.Zero;
                bidStateComponent->CurrentLeader = unchosenPlayer;
                bidStateComponent->InitialTime = bidStateComponent->RemainingTime = game.Settings.BiddingTimeMax;

                var gameStateView = game.Registry.View<GameStateComponent>();
                while (gameStateView.Next(out _, out var gameStateComponent))
                {
                    gameStateComponent->State = GameState.OpenBidding;
                }
            }
            else
            {
                game.Registry.Destroy(bidEntity);

                var gameStateView = game.Registry.View<GameStateComponent>();
                while (gameStateView.Next(out _, out var gameStateComponent))
                {
                    gameStateComponent->State = GameState.ActiveRound;
                }

                game.SetDirty();
                game.Clean();
                game.RoundEnd();
                game.RoundStart();
            }

            game.SetDirty();
        }
    

        public void Serialize(ISerializer serializer)
        {
            Faction.Serialize(serializer);
            Position.Serialize(serializer);
        }

        public ValidationResult Validate(NjordGame game, PlayerID asPlayer)
        {
            Faction faction = game.Assets.GetAsset<Faction>(Faction);
            Predicate predicate = game.Assets.GetAsset<Predicate>(faction.StartLocationPredicate);

            if (!predicate.Passes(game, asPlayer, (ActionTarget)Position))
            {
                return ValidationResult.InvalidTarget;
            }

            return ValidationResult.Success;
        }
    }
}

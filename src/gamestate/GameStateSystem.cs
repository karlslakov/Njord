using Unicorn;

namespace Njord
{
    public class GameStateSystem : NjordSystem
    {
        private EntityId _gameStateEntity;

        public override void SetupGame(NjordGame game)
        {
            _gameStateEntity = game.Registry.CreateEntity();
            game.Registry.AddComponent(_gameStateEntity, new GameStateComponent
            {
                State = GameState.PreGamePause,
                InitialTime = game.Settings.PreGamePauseDuration,
                TimeRemaining = game.Settings.PreGamePauseDuration,
            });
        }

        public override void Start(NjordGame game)
        {
            var view = game.Registry.View<GameStateComponent>();
            view.NextC(out _gameStateEntity, out _);
        }

        // TODO: delete this? why necessary
        public override void OnDirty(NjordGame game)
        {
            var view = game.Registry.View<GameStateComponent>();
            while (view.NextC(out EntityId entity, out _))
            {
                _gameStateEntity = entity;
            }
        }

        public unsafe override void Tick(NjordGame game)
        {
            GameStateComponent* gameStateComponent = game.Registry.GetComponentPtr<GameStateComponent>(_gameStateEntity);

            if (gameStateComponent->InitialTime == -Fix64.One)
                return;

            gameStateComponent->TimeRemaining -= game.DeltaTime;

            if (gameStateComponent->TimeRemaining <= Fix64.Zero)
            {
                switch (gameStateComponent->State)
                {
                    case GameState.PreGamePause:
                        gameStateComponent->State = GameState.OpenBidding;
                        gameStateComponent->InitialTime = gameStateComponent->TimeRemaining = -Fix64.One;
                        StartOpenBidding(game);
                        break;
                    case GameState.FactionSelect:
                        gameStateComponent->State = GameState.ActiveRound;
                        gameStateComponent->InitialTime = gameStateComponent->TimeRemaining = game.Settings.RoundTime;
                        break; // todo: go back to open bidding if not everyone chosen
                    case GameState.ActiveRound:
                        gameStateComponent->State = GameState.BetweenRounds;
                        gameStateComponent->InitialTime = gameStateComponent->TimeRemaining = game.Settings.BiddingTimeMax;
                        break;
                    case GameState.BetweenRounds:
                        gameStateComponent->State = GameState.ActiveRound;
                        gameStateComponent->InitialTime = gameStateComponent->TimeRemaining = game.Settings.RoundTime;
                        break;
                }

                game.SetDirty();
            }
        }

        public override unsafe void RoundEnd(NjordGame game)
        {
            GameStateComponent* gameStateComponent = game.Registry.GetComponentPtr<GameStateComponent>(_gameStateEntity);
            gameStateComponent->Round++;
        }

        public static GameState GetGameState(NjordGame game)
        {
            GameStateSystem gameStateSystem = game.GetService<GameStateSystem>();
            return game.Registry.GetComponent<GameStateComponent>(gameStateSystem._gameStateEntity).State;
        }
        public static int GetRound(NjordGame game)
        {
            GameStateSystem gameStateSystem = game.GetService<GameStateSystem>();
            return game.Registry.GetComponent<GameStateComponent>(gameStateSystem._gameStateEntity).Round;
        }

        private void StartOpenBidding(NjordGame game)
        {
            EntityId biddingEntity = game.Registry.CreateEntity();
            AuctionSettings settings = game.GetService<AuctionSettings>();

            game.Registry.AddComponent(biddingEntity, new BidStateComponent
            {
                CurrentBid = settings.OpenBiddingStartingBid,
                CurrentLeader = new PlayerID(1),
                InitialTime = game.Settings.BiddingTimeMax,
                RemainingTime = game.Settings.BiddingTimeMax
            });
        }
    }
}

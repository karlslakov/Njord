using Godot;
using Unicorn;

namespace Njord
{
    public class GameStateSystem : NjordSystem
    {

        public override void Start(NjordGame game)
        {
            EntityId gameStateEntity = game.Registry.CreateEntity();
            game.Registry.AddComponent(gameStateEntity, new GameStateComponent
            {
                State = GameState.PreGamePause,
                InitialTime = game.Settings.PreGamePauseDuration,
                TimeRemaining = game.Settings.PreGamePauseDuration,
            });
        }

        public unsafe override void Tick(NjordGame game)
        {
            var view = game.Registry.View<GameStateComponent>();
            while (view.Next(out EntityId enity, out GameStateComponent* gameStateComponent))
            {
                if (gameStateComponent->InitialTime == -Fix64.One) continue;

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
        }

        private void StartOpenBidding(NjordGame game)
        {
            EntityId biddingEntity = game.Registry.CreateEntity();
            AuctionSettings settings = game.Dependencies.Get<AuctionSettings>();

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

using Unicorn;

namespace Njord
{
    public class PlaceBidCommand : ICommand
    {
        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            var view = game.Registry.View<BidStateComponent>();

            view.Next(out _, out BidStateComponent* bidStateComponent);

            var gameState = GameStateSystem.GetGameState(game);
            AuctionSettings settings = game.GetService<AuctionSettings>();
            bidStateComponent->CurrentLeader = asPlayer;

            if (gameState == GameState.OpenBidding)
            {
                bidStateComponent->CurrentBid = bidStateComponent->CurrentBid + settings.OpenBiddingBidIncrement;
            }

            bidStateComponent->InitialTime = bidStateComponent->RemainingTime = Fix64.Max(bidStateComponent->InitialTime - game.Settings.BiddingTimeDeltaPerBid, game.Settings.BiddingTimeMin);
            game.SetDirty();
        }

        public void Free()
        {
        }

        public void Serialize(ISerializer serializer)
        {
        }

        public bool Validate(NjordGame game, PlayerID asPlayer)
        {
            var view = game.Registry.View<BidStateComponent>();

            if (!view.NextC(out _, out _))
                return false;
            return true;
        }
    }
}

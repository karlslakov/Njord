using Unicorn;

namespace Njord
{
    public struct PlaceBidCommand : ICommand
    {
        public unsafe void Execute(NjordGame game, PlayerID asPlayer)
        {
            var view = game.Registry.View<BidStateComponent>();

            if (!view.Next(out _, out BidStateComponent* bidStateComponent))
                return;

            var gameState = game.Dependencies.Get<GameStateService>().GetGameState();
            AuctionSettings settings = game.Dependencies.Get<AuctionSettings>();
            bidStateComponent->CurrentLeader = asPlayer;

            if (gameState == GameState.OpenBidding)
            {
                bidStateComponent->CurrentBid = bidStateComponent->CurrentBid + settings.OpenBiddingBidIncrement;
            }

            bidStateComponent->InitialTime = bidStateComponent->RemainingTime = Fix64.Max(bidStateComponent->InitialTime - game.Settings.BiddingTimeDeltaPerBid, game.Settings.BiddingTimeMin);
            game.SetDirty();
        }
    }
}

using System.Text.Json;
using Unicorn;

namespace Njord
{
    public partial class AuctionSettings
    {
        public Fix64 OpenBiddingStartingBid;
        public Fix64 OpenBiddingBidIncrement;

        public override void Parse(JsonElement json, StringRegistry stringRegistry)
        {
            OpenBiddingStartingBid = (Fix64)json.GetProperty("open_bidding_starting_bid").GetDecimal();
            OpenBiddingBidIncrement = (Fix64)json.GetProperty("open_bidding_bid_increment").GetDecimal();
        }
    }
}

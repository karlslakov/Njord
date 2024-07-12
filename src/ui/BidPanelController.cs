using Godot;
using System;

namespace Njord
{
	public partial class BidPanelController : Control
	{
		private Label _bidName;
		private Label _timeRemaining;
		private Label _currentLeader;
		private Label _currentBid;
		private Control _bidTimer;
		private Button _bidButton;

        public override void _Ready()
		{
			_bidName = (Label)FindChild("BidName");
			_timeRemaining = (Label)FindChild("TimeRemaining");
			_currentLeader = (Label)FindChild("CurrentLeader");
			_currentBid = (Label)FindChild("CurrentBid");
			_bidButton = (Button)FindChild("BidButton");
			_bidTimer = (Control)FindChild("BidTimer");

			NjordGame.Instance.Dirty += OnGameDirty;
			OnGameDirty(NjordGame.Instance);
		}

		
		public void OnGameDirty(NjordGame game)
		{
			GameStateService gameStateService = game.Dependencies.Get<GameStateService>();
			GameState gameState = gameStateService.GetGameState();

			bool active = gameState == GameState.OpenBidding;
			Visible = active;

			if (!Visible) return;

            var view = game.Registry.View<BidStateComponent>();
			var settings = game.Dependencies.Get<AuctionSettings>();
            view.NextC(out _, out BidStateComponent bidStateComponent);

			_bidName.Text = "Bid on start order!";
            _currentBid.Text = $"Current Bid: {bidStateComponent.CurrentBid.ToCurrencyString()}";
			_currentLeader.Text = $"Current Leader: {bidStateComponent.CurrentLeader.Id}";
			_bidButton.Text = $"Bid {(bidStateComponent.CurrentBid + settings.OpenBiddingBidIncrement).ToCurrencyString()}";
        }

		public override void _Process(double delta)
		{
			if (!Visible) return;

			var view = NjordGame.Instance.Registry.View<BidStateComponent>();
			view.NextC(out _, out BidStateComponent bidStateComponent);

			_timeRemaining.Text = $"Time Remaining: {bidStateComponent.RemainingTime.ToOneDecimalPlaceString()}s";
			_bidTimer.CustomMinimumSize = new Vector2((float)(bidStateComponent.RemainingTime / bidStateComponent.InitialTime) * Size.X, 10);
		}

		private void _onBidButtonPressed()
		{
			NjordGame.Instance.RunCommand(new PlaceBidCommand(), NjordGame.Instance.LocalPlayer);
		}
	}
}
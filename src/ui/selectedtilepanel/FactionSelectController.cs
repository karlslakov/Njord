using Godot;
using System;
using Unicorn;

namespace Njord
{
	public partial class FactionSelectController : Control
	{
		private TabContainer _factionsContainer;
		private SelectedTilePanelController _selectedTilePanelController;
		
		public override void _Ready()
		{
			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../../..");
			_factionsContainer = (TabContainer)FindChild("FactionsContainer");
			PackedScene factionTab = GD.Load<PackedScene>("res://ui/faction_tab.tscn");

            foreach (var faction in NjordGame.Pres.Assets.FindAssetsOfType<Faction>())
			{
				Control tab = (Control)factionTab.Instantiate();
				tab.Name = faction.DisplayName;
                Label factionName = (Label)tab.FindChild("FactionName");
				Label factionDesc = (Label)tab.FindChild("FactionDesc");
				factionName.Text = faction.DisplayName;
				factionDesc.Text = faction.Description;
				Button selectButton = (Button)tab.FindChild("SelectButton");
				selectButton.Pressed += () => _onSelectPressed(faction.AssetID);
				_factionsContainer.AddChild(tab);
			}

            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
        }


        public void OnGameDirty(NjordGame game)
		{
			var gameState = GameStateSystem.GetGameState(game);

            switch (gameState)
            {
				case GameState.FactionSelect:
					Visible = true;
					break;
				default: Visible = false;
					break;
            }
        }

		private void _onSelectPressed(AssetID faction)
		{
			PlayerID auctionWinner = PlayerID.None;
			var view = NjordGame.Pres.Registry.View<BidStateComponent>();
			while (view.NextC(out _, out var bidStateComponent))
				auctionWinner = bidStateComponent.CurrentLeader;

            ClientGameRunner.Instance.RunCommand(new PlaceHQCommand { Faction = faction, Position = SelectedTilePanelController.SelectedTile });
			_selectedTilePanelController.Close();
        }
	}
}
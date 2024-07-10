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
			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../..");
			_factionsContainer = (TabContainer)FindChild("FactionsContainer");
			PackedScene factionTab = GD.Load<PackedScene>("res://ui/faction_tab.tscn");

            foreach (var faction in NjordGame.Instance.Assets.FindAssetsOfType<Faction>())
			{
				Control tab = (Control)factionTab.Instantiate();
				tab.Name = NjordGame.Instance.StringRegistry.GetString(faction.DisplayName);
                Label factionName = (Label)tab.FindChild("FactionName");
				Label factionDesc = (Label)tab.FindChild("FactionDesc");
				factionName.Text = NjordGame.Instance.StringRegistry.GetString(faction.DisplayName);
				factionDesc.Text = NjordGame.Instance.StringRegistry.GetString(faction.Description);
				Button selectButton = (Button)tab.FindChild("SelectButton");
				selectButton.Pressed += () => _onSelectPressed(faction.AssetNameID);
				_factionsContainer.AddChild(tab);
			}

			OnGameDirty(NjordGame.Instance);
			NjordGame.Instance.Dirty += OnGameDirty;
		}

		
		public void OnGameDirty(NjordGame game)
		{
            GameState gameState = NjordGame.Instance.Dependencies.Get<GameStateService>().GetGameState();
            switch (gameState)
            {
				case GameState.PreGamePause:
				case GameState.FactionSelect:
				case GameState.OpenBidding:
					Visible = true;
					break;
				default: Visible = false;
					break;
            }
        }

		private void _onSelectPressed(StringID faction)
		{
            NjordGame.Instance.RunCommand(new PlaceHQCommand(faction, SelectedTilePanelController.SelectedTile), new PlayerID(1));
			_selectedTilePanelController.Close();
        }
	}
}
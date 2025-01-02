using Godot;

namespace Njord
{
    public partial class ChooseActionPanelController : MultiPanel<ChooseActionPanelController.PanelState>
	{
        public enum PanelState
        {
            BuildingsPanel,
			OwnedPropertyPanel,
			//BuildingInfoPanel
        }

        private SelectedTilePanelController _selectedTilePanelController;
		private IEnumerable<BuildingData> _allBuildings;
		
		public override void _Ready()
		{
			base._Ready();

			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../../..");
			_allBuildings = NjordGame.Instance.Assets.FindAssetsOfType<BuildingData>();

            GetNode<MapPresentation>("/root/Main/TileMap").TileClicked += TileClicked;

            NjordGame.Instance.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Instance);
        }

        private void TileClicked(MapPosition pos)
        {
			if (!Visible)
				return;

			NjordGame game = NjordGame.Instance;
            PlayerID tileOwner = game.Dependencies.Get<PropertySystem>().GetOwner(pos);
            if (tileOwner == game.LocalPlayer)
            {
				SetActive(PanelState.OwnedPropertyPanel);
            }
			else
			{
				SetActive(PanelState.OwnedPropertyPanel);
			}
        }

        public void OnGameDirty(NjordGame game)
		{
            var gameState = game.Dependencies.Get<GameStateSystem>().GetGameState();

            switch (gameState)
            {
				case GameState.ActiveRound:
					Visible = true;
					break;
				default: Visible = false;
					break;
            }
        }

		public void BuildPressed()
		{
			SetActive(PanelState.BuildingsPanel);

			var buildingsContainer = GetPanel<CachedDynamicContentContainer>(PanelState.BuildingsPanel);

			var game = NjordGame.Instance;

			using (buildingsContainer.BeginUpdate())
			{
				foreach (var building in _allBuildings)
				{
					string name = game.StringRegistry.GetString(building.AssetNameID);
					if (buildingsContainer.ShouldCreate(name, out var add))
					{
                        Button button = new Button();
                        button.Name = name;
						button.SizeFlagsHorizontal = SizeFlags.Fill;
                        button.Text = name;
						button.Pressed += () => OnBuildClicked(building);
						add(button);
                    }
				}
			}
		}

		private void OnBuildClicked(BuildingData building)
		{
			PlaceBuildingCommand command = new PlaceBuildingCommand(building.AssetNameID, SelectedTilePanelController.SelectedTile);
			NjordGame.Instance.RunCommand(command, NjordGame.Instance.LocalPlayer);
		}

		public void BackPressed()
		{
			SetActive(PanelState.OwnedPropertyPanel);
		}
	}
}
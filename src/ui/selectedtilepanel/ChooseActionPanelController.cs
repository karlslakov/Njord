using Godot;
using Unicorn;

namespace Njord
{
    public partial class ChooseActionPanelController : MultiPanel<ChooseActionPanelController.PanelState>
	{
		static readonly string _buildBuildingButton = "Build Building";

        public enum PanelState
        {
            BuildingsPanel,
			MainPanel,
			BuildingInfoPanel
        }

        private SelectedTilePanelController _selectedTilePanelController;
		private Button _backButton;
		
		public override void _Ready()
		{
			base._Ready();

			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../../..");
			_backButton = GetNode<Button>("Back Button");

            GetNode<MapPresentation>("/root/Main/TileMap").TileClicked += TileClicked;

            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
        }

		private void PopulateMain(NjordGame game, MapPosition pos)
		{
			var mainPanel = GetPanel<DynamicContentContainerString>(PanelState.MainPanel);
            PlayerID tileOwner = PropertySystem.GetOwner(game, pos);

            using (mainPanel.BeginUpdate())
			{
				if (tileOwner == game.LocalPlayer)
				{
					if (mainPanel.Key(_buildBuildingButton, out var element, out var addFunc))
					{
                        Button button = new Button();
						button.Name = _buildBuildingButton;
                        button.SizeFlagsHorizontal = SizeFlags.Fill;
                        button.Text = _buildBuildingButton;
						button.Pressed += BuildPressed;
                        addFunc.Add(Element.Create(button));
                    }
				}

				if (!tileOwner.HasValue())
				{
					if (!PropertySystem.HasDeposit(game, pos))
					{
						var view = game.Registry.View<ActionComponent, PlaceDepositActionComponent>();
						while (view.NextC(out var actionEntity, out var _, out var placeDepositActionComponent))
						{
							string key = "property_" + placeDepositActionComponent.Radius;

							if (mainPanel.Key(key, out var element, out var addFunc))
							{
								Button button = new Button();
								button.Name = key;
								button.SizeFlagsHorizontal = SizeFlags.Fill;
								button.Text = GenerateTextForProperty(placeDepositActionComponent);
								button.Pressed += () => OnPlaceDepositClicked(actionEntity);
								addFunc.Add(Element.Create(button));
							}
						}
					}
				}
            }
		}

		private static string GenerateTextForProperty(PlaceDepositActionComponent actionComponent)
		{
			// ring of radius 0 has 1 tile
			// ring of radius 1 has 6, 2->12, 3->18, etc.
			// area = 1 + 6 + 12 + 18...
			// = 1 + 6(1 + 2 + 3 ...) = 1 + 6n(n+1)/2
			int numTiles = 1 + 3 * actionComponent.Radius * (actionComponent.Radius + 1);

			Fix64 cost = actionComponent.CostPerTile * (Fix64)numTiles;
			switch (actionComponent.Radius)
			{
				case 0: return $"Place deposit on this tile ({cost.ToCurrencyString()})";
				default: return $"Place {actionComponent.Radius} radius deposit\n around this tile ({cost.ToCurrencyString()})";
			}
		}

		private void OnPlaceDepositClicked(EntityId actionEntity)
		{
            TakeActionCommand command = new TakeActionCommand { Action = actionEntity, Targets = new ActionTargets(SelectedTilePanelController.SelectedTile) };
            ClientGameRunner.Instance.RunCommand(command);
        }

        public override void SetActive(PanelState value)
        {
			_backButton.Visible = value != PanelState.MainPanel;
            base.SetActive(value);
        }

        private void TileClicked(MapPosition pos)
        {
			if (!Visible)
				return;

            SetActive(PanelState.MainPanel);
			PopulateMain(NjordGame.Pres, pos);
        }

        public void OnGameDirty(NjordGame game)
		{
			var gameState = GameStateSystem.GetGameState(game);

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

			var buildingsContainer = GetPanel<DynamicContentContainerString>(PanelState.BuildingsPanel);

			var game = NjordGame.Pres;

			using (buildingsContainer.BeginUpdate())
			{
				var view = game.Registry.View<ActionComponent, BuildBuildingActionComponent>();
				while (view.NextC(out var actionEntity, out var _, out var buildActionComponent))
				{
					string name = game.Assets.GetAssetName(buildActionComponent.Building);
					if (buildingsContainer.Key(name, out var element, out var addFunc))
					{
                        Button button = new Button();
                        button.Name = name;
						button.SizeFlagsHorizontal = SizeFlags.Fill;
                        button.Text = name;
						button.Pressed += () => OnBuildClicked(actionEntity, buildActionComponent.Building);
						addFunc.Add(Element.Create(button));
                    }
				}
			}
		}

		private void OnBuildClicked(EntityId actionEntity, AssetID building)
		{
			SetActive(PanelState.BuildingInfoPanel);
			var panel = GetPanel<BuildingInfoPanelController>(PanelState.BuildingInfoPanel);
			panel.SetSelectedBuilding(actionEntity, building);
		}

		public void BackPressed()
		{
			SetActive(PanelState.MainPanel);
		}
	}
}
using Godot;
using Unicorn;

namespace Njord
{
    public partial class ChooseActionPanelController : MultiPanel<ChooseActionPanelController.PanelState>
	{
        public enum PanelState
        {
            BuildingsPanel,
			OwnedPropertyPanel,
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

        public override void SetActive(PanelState value)
        {
			_backButton.Visible = value != PanelState.OwnedPropertyPanel;
            base.SetActive(value);
        }

        private void TileClicked(MapPosition pos)
        {
			if (!Visible)
				return;

			NjordGame game = NjordGame.Pres;
			PlayerID tileOwner = PropertySystem.GetOwner(game, pos);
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
			SetActive(PanelState.OwnedPropertyPanel);
		}
	}
}
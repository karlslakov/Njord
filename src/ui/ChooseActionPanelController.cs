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
			//BuildingInfoPanel
        }

        private SelectedTilePanelController _selectedTilePanelController;
		
		public override void _Ready()
		{
			base._Ready();

			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../../..");

            GetNode<MapPresentation>("/root/Main/TileMap").TileClicked += TileClicked;

            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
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

			var buildingsContainer = GetPanel<CachedDynamicContentContainer>(PanelState.BuildingsPanel);

			var game = NjordGame.Pres;

			using (buildingsContainer.BeginUpdate())
			{
				var view = game.Registry.View<ActionComponent, BuildBuildingActionComponent>();
				while (view.NextC(out var actionEntity, out var _, out var buildActionComponent))
				{
					string name = game.Assets.GetAssetName(buildActionComponent.Building);
					if (buildingsContainer.ShouldCreate(name, out var add))
					{
                        Button button = new Button();
                        button.Name = name;
						button.SizeFlagsHorizontal = SizeFlags.Fill;
                        button.Text = name;
						button.Pressed += () => OnBuildClicked(actionEntity);
						add(button);
                    }
				}
			}
		}

		private void OnBuildClicked(EntityId actionEntity)
		{
			TakeActionCommand command = new TakeActionCommand
			{
				Action = actionEntity,
				Targets = new ActionTargets(SelectedTilePanelController.SelectedTile)
			};			
			NjordGame.Pres.RunCommand(command, NjordGame.Pres.LocalPlayer);
		}

		public void BackPressed()
		{
			SetActive(PanelState.OwnedPropertyPanel);
		}
	}
}
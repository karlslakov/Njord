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
				var view = game.Registry.View<ActionComponent, BuildBuildingActionComponent>();
				while (view.NextC(out var actionEntity, out var _, out var buildActionComponent))
				{
					string name = game.StringRegistry.GetString(buildActionComponent.Building);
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
			NjordGame.Instance.RunCommand(command, NjordGame.Instance.LocalPlayer);
		}

		public void BackPressed()
		{
			SetActive(PanelState.OwnedPropertyPanel);
		}
	}
}
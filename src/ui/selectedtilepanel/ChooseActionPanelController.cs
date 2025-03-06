using Godot;
using Unicorn;

namespace Njord
{
    public partial class ChooseActionPanelController : MultiPanel<ChooseActionPanelController.PanelState>
	{
		static readonly string _buildBuildingButton = "Build Building";
		static readonly string _specialActionsCont = "Special Actions";

        public enum PanelState
        {
            BuildingsPanel,
			MainPanel
		}

        private SelectedTilePanelController _selectedTilePanelController;
		private Button _backButton;

		private TooltipPanel _tooltip;
		
		public override void _Ready()
		{
			base._Ready();

			_selectedTilePanelController = GetNode<SelectedTilePanelController>("../../..");
			_backButton = GetNode<Button>("Back Button");
			_tooltip = (TooltipPanel)GD.Load<PackedScene>("res://ui/tooltip.tscn").Instantiate();
			_tooltip.SetSize(new Vector2(200, 200));
			Control tooltipContainer = new Control();
			tooltipContainer.MouseFilter = MouseFilterEnum.Ignore;
			tooltipContainer.SetAnchorsPreset(LayoutPreset.FullRect);
			tooltipContainer.AddChild(_tooltip);
			AddChild(tooltipContainer);
			_tooltip.Visible = false;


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
					EntityId buildingEntity = BuildingsSystem.GetBuilding(game, pos);

					if (buildingEntity.HasValue())
					{
						if (game.Registry.TryGetComponent<SpecialActionsComponent>(buildingEntity, out var specialActionsComp))
						{
							if (mainPanel.Key(_specialActionsCont, out var element, out var addFunc))
							{
								DynamicContentContainerString owner = new DynamicContentContainerString();
								GridContainer content = new GridContainer();
								content.Name = "Content";
								owner.AddChild(content);
								content.Owner = owner;
								content.Columns = 3;
								content.SetAnchorsPreset(LayoutPreset.FullRect);
								element = Element.Create<EntityId, EntityId>(owner, (head, source) => UpdateSpecialActionsContainer(game, owner, head, source));
								addFunc.Add(element);
							}
							element.Update(specialActionsComp.SpecialActionsHead, buildingEntity); // todo: add checksum/cmd history count/something to make it know it needs to update if that changed
						}
					}
					else if (mainPanel.Key(_buildBuildingButton, out var element, out var addFunc))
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
						var view = game.Registry.View<PlaceDepositActionComponent>();
						while (view.NextC(out var actionEntity, out var placeDepositActionComponent))
						{
							string key = "property_" + placeDepositActionComponent.Radius;
                            TakeActionCommand command = new TakeActionCommand { Action = actionEntity, Targets = new ActionTargets(SelectedTilePanelController.SelectedTile) };

                            if (mainPanel.Key(key, out var element, out var addFunc))
							{
								string text = GenerateTextForProperty(placeDepositActionComponent);
								CreateActionButton(key, text, () => UpdateCmdSelectedTileTarget(command), addFunc, null, out element);
							}
						}
					}
				}
            }
		}

		private void UpdateSpecialActionsContainer(NjordGame game, DynamicContentContainerString container, EntityId specialActionsHead, EntityId buildingEntity)
		{
			using (container.BeginUpdate())
			{
				PresentationStrings strings = game.GetService<PresentationStrings>();
				var iter = game.IterateEntityList<AssetListComponent>(specialActionsHead);
				while (iter.NextC(out _, out var specialAction))
				{
					string name = strings.GetName(specialAction.Asset);
					TakeActionCommand command = new TakeActionCommand { Action = ActionsSystem.GetActionEntity(game, specialAction.Asset), SourceEntity = buildingEntity, Targets = default };
					ValidationResult validationResult = ActionsSystem.ValidateAction(game, command.Action, command.SourceEntity, game.LocalPlayer, default, true);
					ButtonStatus buttonStatus = ValidationUtils.GetButtonStatus(validationResult);
					if (buttonStatus == ButtonStatus.Invisible)
						continue;

					if (container.Key(name, out var element, out var adder))
					{
						CreateActionButton(name, name, () => command, adder, () => ShowSpecialActionTooltip(specialAction.Asset, buildingEntity), out element);
					}
					element.Update(buttonStatus == ButtonStatus.Enabled);
				}
			}
        }

		public TakeActionCommand UpdateCmdSelectedTileTarget(TakeActionCommand cmd)
		{
			cmd.Targets[0] = SelectedTilePanelController.SelectedTile;
			return cmd;
		}


		private void CreateActionButton(string name, string text, Func<TakeActionCommand> cmd, DynamicContentContainer<string>.AddFunc adder, Action showTooltip, out Element element)
		{
            Button button = new Button();
            button.Name = name;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.Text = text;
			button.Pressed += () =>
			{
				ClientGameRunner.Instance.RunCommand(cmd());
				_selectedTilePanelController.Close();
			};

			if (showTooltip != null)
			{
				button.MouseEntered += showTooltip;
				button.MouseExited += HideTooltip;
			}
			element = Element.Create(button, (bool isEnabled) => button.Disabled = !isEnabled);
            adder.Add(element);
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

			if (Visible)
			{
				switch (Current)
				{
					case PanelState.BuildingsPanel:
						BuildPressed();
						break;
					case PanelState.MainPanel:
						PopulateMain(game, SelectedTilePanelController.SelectedTile);
						break;
				}
			}
        }

        public override void _PhysicsProcess(double delta)
        {
			if (_tooltip.Visible)
			{
				Vector2 pos = GetLocalMousePosition() + new Vector2(5, 5);
				pos.X = Math.Min(pos.X, Size.X - _tooltip.Size.X);
				pos.Y = Math.Min(pos.Y, Size.Y - _tooltip.Size.Y);
				
				_tooltip.Position = pos;
			}
        }

        public void BuildPressed()
		{
			SetActive(PanelState.BuildingsPanel);

			var buildingsContainer = GetPanel<DynamicContentContainerString>(PanelState.BuildingsPanel);

			var game = NjordGame.Pres;

			using (buildingsContainer.BeginUpdate())
			{
				var view = game.Registry.View<BuildBuildingActionComponent>();
				var strings = game.GetService<PresentationStrings>();
				while (view.NextC(out var actionEntity, out var buildActionComponent))
				{
					string name = strings.GetName(buildActionComponent.Building);
					TakeActionCommand cmd = new TakeActionCommand { Action = actionEntity, Targets = new ActionTargets(SelectedTilePanelController.SelectedTile) };
					ValidationResult validationResult = ActionsSystem.ValidateAction(game, actionEntity, default, game.LocalPlayer, cmd.Targets, true);
					ButtonStatus buttonStatus = ValidationUtils.GetButtonStatus(validationResult);
                    if (buttonStatus == ButtonStatus.Invisible)
						continue;

                    if (buildingsContainer.Key(name, out var element, out var addFunc))
					{
						CreateActionButton(name, name, () => UpdateCmdSelectedTileTarget(cmd), addFunc, () => ShowBuildingTooltip(actionEntity, buildActionComponent.Building), out element);
					}
					
					element.Update(buttonStatus == ButtonStatus.Enabled);
                }
			}
		}

		private void ShowBuildingTooltip(EntityId actionEntity, AssetID building)
		{
            NjordGame game = NjordGame.Pres;
            PresentationStrings strings = game.GetService<PresentationStrings>();

            _tooltip.Begin();
			_tooltip.Title(strings.GetName(building));

			if (strings.TryGetDescription(building, out var desc))
			{
				_tooltip.Desc(desc, Colors.LightGray, true);
			}

			int buildTime = BuildingsSystem.GetConstructionTime(game, building, SelectedTilePanelController.SelectedTile, NjordGame.Pres.LocalPlayer);
			string buildText = buildTime switch
			{
				0 => "Instant",
				1 => "1 round",
				_ => buildTime.ToString() + " rounds"
			};
			_tooltip.Desc("Construction time: " + buildText, Colors.SaddleBrown, false);

			_tooltip.Cost(game.Registry.GetComponent<CostComponent>(actionEntity).ResourceEntity);
			_tooltip.UpkeepIncome(building);

			_tooltip.Finish();
        }

		private void ShowSpecialActionTooltip(AssetID action, EntityId sourceEntity)
		{
			NjordGame game = NjordGame.Pres;
			ResourceTextures textures = game.GetService<ResourceTextures>();
			PresentationStrings strings = game.GetService<PresentationStrings>();

			EntityId actionEntity = ActionsSystem.GetActionEntity(game, action);
			BlueprintComponent blueprint = game.Registry.GetComponent<BlueprintComponent>(actionEntity);
			ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);

			_tooltip.Begin();
			_tooltip.Title(strings.GetName(blueprint.BlueprintID));
            
			if (strings.TryGetDescription(blueprint.BlueprintID, out var desc))
			{
				_tooltip.Desc(desc, Colors.LightGray, true);
			}

			int cd = ActionsSystem.GetCooldown(game, actionEntity, sourceEntity, game.LocalPlayer, default);
			string cdText = cd switch
			{
				0 => "Instant",
				1 => "1 round",
				_ => cd.ToString() + " rounds"
			};
			string preamble = actionComponent.CooldownInverted ?
				"Research time: " : // can generalize if needed
				"Cooldown time: ";
			_tooltip.Desc(preamble + cdText, Colors.LightBlue, false);		
		
			if (game.Registry.TryGetComponent<CostComponent>(actionEntity, out var costComponent))
			{
				_tooltip.Cost(costComponent.ResourceEntity);
			}

			_tooltip.Finish();
        }

        private void HideTooltip()
		{
			_tooltip.Visible = false;
		}

		public void BackPressed()
		{
			SetActive(PanelState.MainPanel);
		}
	}
}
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
							PresentationStrings strings = game.GetService<PresentationStrings>();
							var iter = game.IterateEntityList<AssetListComponent>(specialActionsComp.SpecialActionsHead);
							while (iter.NextC(out _, out var specialAction))
							{
								string name = strings.GetName(specialAction.Asset);
                                TakeActionCommand command = new TakeActionCommand { Action = ActionsSystem.GetActionEntity(game, specialAction.Asset), SourceEntity = buildingEntity, Targets = default };
								ValidationResult validationResult = ActionsSystem.ValidateAction(game, command.Action, command.SourceEntity, game.LocalPlayer, default, true);
								ButtonStatus buttonStatus = ValidationUtils.GetButtonStatus(validationResult);
								if (buttonStatus == ButtonStatus.Invisible)
									continue;
								
                                if (mainPanel.Key(name, out var element, out var adder))
								{
									CreateActionButton(name, name, () => command, adder, () => ShowSpecialActionTooltip(specialAction.Asset, buildingEntity), out element);
                                }
								element.Update(buttonStatus == ButtonStatus.Enabled);
							}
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

		public TakeActionCommand UpdateCmdSelectedTileTarget(TakeActionCommand cmd)
		{
			cmd.Targets[0] = SelectedTilePanelController.SelectedTile;
			return cmd;
		}


		private void CreateActionButton(string name, string text, Func<TakeActionCommand> cmd, DynamicContentContainer<string>.AddFunc adder, Action showTooltip, out Element element)
		{
            Button button = new Button();
            button.Name = name;
            button.SizeFlagsHorizontal = SizeFlags.Fill;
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
            ResourceTextures textures = game.GetService<ResourceTextures>();
			PresentationStrings strings = game.GetService<PresentationStrings>();

			const int ICON_SIZE = 30;

            RichTextLabel lbl = _tooltip.Label;
            Font font = lbl.GetThemeFont("normal_font");
            int fontSize = lbl.GetThemeFontSize("normal_font_size");
			float lineSpacing = lbl.GetThemeConstant("line_separation");
            float letterHeight = font.GetHeight(fontSize) + lineSpacing;
			float imageHeight = ICON_SIZE + lineSpacing;
            float height = 0;

            lbl.Clear();
			lbl.AppendText("[center]");
			lbl.AddText(strings.GetName(building));
			lbl.Newline();
			height += letterHeight;

			if (strings.TryGetDescription(building, out var desc))
			{
				lbl.PushColor(Colors.LightGray);
				lbl.PushItalics();
				lbl.PushFontSize(fontSize - 3);
				lbl.AddText(desc);
				lbl.Pop();
				lbl.Pop();
				lbl.Pop();
				lbl.Newline();
				height += letterHeight;
			}

			int buildTime = BuildingsSystem.GetConstructionTime(game, building, SelectedTilePanelController.SelectedTile, NjordGame.Pres.LocalPlayer);
			lbl.PushColor(Colors.SaddleBrown);
			lbl.PushFontSize(fontSize - 3);
			lbl.AddText("Construction Time: ");
			switch (buildTime)
			{
				case 0: lbl.AddText("Instant"); break;
				case 1: lbl.AddText("1 round"); break;
				default: lbl.AddText(buildTime.ToString()); lbl.AddText(" rounds"); break;
			}
			lbl.Pop();
			lbl.Pop();
			lbl.Newline();
			height += letterHeight;
			
			using (Pool<List<KeyValuePair<AssetID, Fix64>>>.Use(out var cost)) 
			{
                var iter = game.IterateEntityList<ResourceStoreChildComponent>(game.Registry.GetComponent<CostComponent>(actionEntity).ResourceEntity);
                while (iter.NextC(out _, out var resourceComponent))
                {
					cost.Add(new KeyValuePair<AssetID, Fix64>(resourceComponent.Resource, resourceComponent.Amount));
                }

				if (cost.Count == 0)
				{
					lbl.PushColor(Colors.Green);
					lbl.AddText("Free");
					lbl.Pop();
					lbl.Newline();
					height += letterHeight;
				}
				else
				{
					lbl.PushTable(cost.Count);
					foreach (var kvp in cost)
					{
						lbl.PushCell();
						string displayName = game.GetService<PresentationStrings>().GetName(kvp.Key);
						lbl.AddImage(textures.GetTexture(kvp.Key), ICON_SIZE, ICON_SIZE, tooltip: displayName);
						lbl.AddText("x");
						lbl.AddText(kvp.Value.ToOneDecimalPlaceString());
						lbl.Pop();
					}
					height += imageHeight;
					lbl.PopAll();
				}
            }

            using (Pool<ResourceDict>.Use(out var income))
            {
                using (Pool<ResourceDict>.Use(out var upkeep))
                {
                    BuildingsSystem.ProjectIncomeUpkeep(game, building, SelectedTilePanelController.SelectedTile, NjordGame.Pres.LocalPlayer, income, upkeep);

					lbl.PushTable(2);

					var incomeIter = income.GetEnumerator();
					var upkeepIter = upkeep.GetEnumerator();

					for (int i = 0; i < Math.Max(income.Count, upkeep.Count); i++)
					{
						if (incomeIter.MoveNext())
						{
							var kvp = incomeIter.Current;
                            string displayName = game.GetService<PresentationStrings>().GetName(kvp.Key);
							lbl.PushCell();
							lbl.PushColor(Colors.Green);
							lbl.AddText("+");
                            lbl.AddText(kvp.Value.ToOneDecimalPlaceString());
                            lbl.AddText("x");
							lbl.Pop();
                            lbl.AddImage(textures.GetTexture(kvp.Key), ICON_SIZE, ICON_SIZE, tooltip: displayName);
							lbl.Pop();
                        }
						else
						{
							lbl.PushCell();
							lbl.Pop();
						}
                        if (upkeepIter.MoveNext())
                        {
                            var kvp = upkeepIter.Current;
                            string displayName = game.GetService<PresentationStrings>().GetName(kvp.Key);
                            lbl.PushCell();
							lbl.PushColor(Colors.Red);
                            lbl.AddText("-");
                            lbl.AddText(kvp.Value.ToOneDecimalPlaceString());
                            lbl.AddText("x");
							lbl.Pop();
                            lbl.AddImage(textures.GetTexture(kvp.Key), ICON_SIZE, ICON_SIZE, tooltip: displayName);
                            lbl.Pop();
                        }
                        else
                        {
                            lbl.PushCell();
                            lbl.Pop();
                        }
						height += imageHeight;
                    }
					lbl.Pop();
                }
            }
			
			_tooltip.SetSize(new Vector2(200, height));
			_tooltip.Visible = true;
        }

		private void ShowSpecialActionTooltip(AssetID action, EntityId sourceEntity)
		{
			NjordGame game = NjordGame.Pres;
			ResourceTextures textures = game.GetService<ResourceTextures>();
			PresentationStrings strings = game.GetService<PresentationStrings>();

			EntityId actionEntity = ActionsSystem.GetActionEntity(game, action);
			BlueprintComponent blueprint = game.Registry.GetComponent<BlueprintComponent>(actionEntity);
			ActionComponent actionComponent = game.Registry.GetComponent<ActionComponent>(actionEntity);

			const int ICON_SIZE = 30;

			RichTextLabel lbl = _tooltip.Label;
			Font font = lbl.GetThemeFont("normal_font");
			int fontSize = lbl.GetThemeFontSize("normal_font_size");
			float lineSpacing = lbl.GetThemeConstant("line_separation");
			float letterHeight = font.GetHeight(fontSize) + lineSpacing;
			float imageHeight = ICON_SIZE + lineSpacing;
			float height = 0;

			lbl.Clear();
			lbl.AppendText("[center]");
			lbl.AddText(strings.GetName(blueprint.BlueprintID));
			lbl.Newline();
			height += letterHeight;

			if (strings.TryGetDescription(blueprint.BlueprintID, out var desc))
			{
				lbl.PushColor(Colors.LightGray);
				lbl.PushItalics();
				lbl.PushFontSize(fontSize - 3);
				lbl.AddText(desc);
				lbl.Pop();
				lbl.Pop();
				lbl.Pop();
				lbl.Newline();
				height += letterHeight;
			}

			int cd = ActionsSystem.GetCooldown(game, actionEntity, sourceEntity, game.LocalPlayer, default);
			lbl.PushColor(Colors.CadetBlue);
			lbl.PushFontSize(fontSize - 3);
			if (actionComponent.CooldownInverted)
				lbl.AddText("Research Time: "); // can generalize if needed
			else
				lbl.AddText("Cooldown Time: ");
			switch (cd)
			{
				case 0: lbl.AddText("Instant"); break;
				case 1: lbl.AddText("1 round"); break;
				default: lbl.AddText(cd.ToString()); lbl.AddText(" rounds"); break;
			}
			lbl.Pop();
			lbl.Pop();
			lbl.Newline();
			height += letterHeight;

			if (game.Registry.TryGetComponent<CostComponent>(actionEntity, out var costComponent))
			{
				using (Pool<List<KeyValuePair<AssetID, Fix64>>>.Use(out var cost))
				{
					var iter = game.IterateEntityList<ResourceStoreChildComponent>(costComponent.ResourceEntity);
					while (iter.NextC(out _, out var resourceComponent))
					{
						cost.Add(new KeyValuePair<AssetID, Fix64>(resourceComponent.Resource, resourceComponent.Amount));
					}

					if (cost.Count == 0)
					{
						lbl.PushColor(Colors.Green);
						lbl.AddText("Free");
						lbl.Pop();
						lbl.Newline();
						height += letterHeight;
					}
					else
					{
						lbl.PushTable(cost.Count);
						foreach (var kvp in cost)
						{
							lbl.PushCell();
							string displayName = game.GetService<PresentationStrings>().GetName(kvp.Key);
							lbl.AddImage(textures.GetTexture(kvp.Key), ICON_SIZE, ICON_SIZE, tooltip: displayName);
							lbl.AddText("x");
							lbl.AddText(kvp.Value.ToOneDecimalPlaceString());
							lbl.Pop();
						}
						height += imageHeight;
						lbl.PopAll();
					}
				}
			}

            _tooltip.SetSize(new Vector2(200, height));
            _tooltip.Visible = true;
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
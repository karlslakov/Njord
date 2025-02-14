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
								if (mainPanel.Key(name, out var element, out var adder))
								{
                                    Button button = new Button();
									button.Name = name;
                                    button.SizeFlagsHorizontal = SizeFlags.Fill;
									button.Text = name;
                                    button.Pressed += () =>
									{
                                        TakeActionCommand command = new TakeActionCommand { Action = ActionsSystem.GetActionEntity(game, specialAction.Asset), Targets = default };
                                        ClientGameRunner.Instance.RunCommand(command);
                                    };
                                    adder.Add(Element.Create(button));
                                }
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

                    bool enabled = true;
                    if (game.Registry.HasComponent<ActionPredicatesComponent>(actionEntity))
                    {
                        ActionPredicatesComponent actionPredicates = game.Registry.GetComponent<ActionPredicatesComponent>(actionEntity);
                        if (actionPredicates.GenericPredicate != default)
                        {
                            Predicate predicate = game.Assets.GetAsset<Predicate>(actionPredicates.GenericPredicate);
							if (!predicate.Passes(game, game.LocalPlayer, new Optional<ActionTarget>(SelectedTilePanelController.SelectedTile)))
								continue;
                        }

                        if (game.Registry.TryGetComponent<ActionPredicateChildComponent>(actionPredicates.Head, out var placementPredicate))
                        {
                            Predicate predicate = game.Assets.GetAsset<Predicate>(placementPredicate.Predicate);
                            enabled = predicate.Passes(game, game.LocalPlayer, new Optional<ActionTarget>(SelectedTilePanelController.SelectedTile));
                        }
                    }

                    if (buildingsContainer.Key(name, out var element, out var addFunc))
					{
						Button button = new Button();
						button.Name = name;
						button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
						button.Text = name;
						button.MouseEntered += () => ShowTooltip(actionEntity, buildActionComponent.Building);
						button.MouseExited += HideTooltip;
						button.Pressed += () =>
						{
							TakeActionCommand command = new TakeActionCommand { Action = actionEntity, Targets = new ActionTargets(SelectedTilePanelController.SelectedTile) };
							ClientGameRunner.Instance.RunCommand(command);
						};
						element = Element.Create(button, (bool isEnabled) => button.Disabled = !isEnabled);
                        addFunc.Add(element);
					}

					
					element.Update(enabled);
                }
			}
		}

		private void ShowTooltip(EntityId actionEntity, AssetID building)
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

		private void HideTooltip()
		{
			_tooltip.Visible = false;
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
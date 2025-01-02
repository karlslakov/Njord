using Godot;
using Unicorn;

namespace Njord
{
    public partial class SelectedTilePanelController : Control
    {
        private static Color INDICATOR_COLOR_A = new Color(1f, 50f / 255f, 0f);
        private static Color INDICATOR_COLOR_B = new Color(1f, 150f / 255f, 0f);
        private const float INDICATOR_SCALE_A = 0.6f;
        private const float INDICATOR_SCALE_B = 0.8f;

        private Sprite2D _selectedIndicator;
        private MapPresentation _mapPresentation;
        private Control _chooseActionsPanel;

        public static MapPosition SelectedTile;

        private Label _title;
        private Label _tileInfoName;
        private Label _tileInfoSubtext;

        public override void _Ready()
        {
            _selectedIndicator = new Sprite2D();
            _selectedIndicator.Texture = GD.Load<Texture2D>("res://art/selected_indicator.png");

            _title = (Label)FindChild("PanelTitle");
            _tileInfoName = (Label)FindChild("TileInfoName");
            _tileInfoSubtext = (Label)FindChild("TileInfoSubtext");

            _mapPresentation = GetNode<MapPresentation>("/root/Main/TileMap");
            _mapPresentation.TileClicked += TileClicked;
            _mapPresentation.AddChild(_selectedIndicator);

            Visible = false;
            _selectedIndicator.Visible = false;

            OnGameDirty(NjordGame.Instance);
            NjordGame.Instance.Dirty += OnGameDirty;
        }

        private void TileClicked(MapPosition position)
        {
            SelectedTile = position;
            _selectedIndicator.Visible = true;
            _selectedIndicator.Position = _mapPresentation.MapToLocal(position);

            NjordGame game = NjordGame.Instance;
            Tile tile = game.Dependencies.Get<WorldMap>().GetTile(position);
            TileType tileType = game.Assets.GetAsset<TileType>(tile.TileType);

            _tileInfoName.Text = game.StringRegistry.GetString(tileType.AssetNameID);

            string tags = string.Join(",", game.StringRegistry.GetIds(tile.Tags).Select(x => game.StringRegistry.GetString(x)));

            PlayerID owner = game.Dependencies.Get<PropertySystem>().GetOwner(position);
            string playerName = "Unowned";
            if (owner.HasValue())
            {
                EntityId playerEntity = game.Dependencies.Get<PlayerSystem>().GetPlayer(owner);
                playerName = game.StringRegistry.GetString(game.Registry.GetComponent<PlayerComponent>(playerEntity).Name);
            }
            _tileInfoSubtext.Text = $"{tile.Position}\n{playerName}\n{tags}";
            
            Visible = true;
        }

        public void OnGameDirty(NjordGame game)
        {
            var gameState = game.Dependencies.Get<GameStateSystem>().GetGameState();
            switch (gameState)
            {
                case GameState.FactionSelect:
                    _title.Text = "Choose your faction";
                    break;
                case GameState.ActiveRound:
                    _title.Text = "Select action";
                    break;

                default:
                    _title.Text = "Bad gamestate";
                    break;
            }
        }

        public override void _Process(double delta)
        {
            if (!Visible) return;

            float t = (1f + Mathf.Sin(Time.GetTicksMsec() * 0.01f)) * 0.5f;
            _selectedIndicator.Modulate = INDICATOR_COLOR_A.Lerp(INDICATOR_COLOR_B, t);
            _selectedIndicator.Scale = Vector2.One * Mathf.Lerp(INDICATOR_SCALE_A, INDICATOR_SCALE_B, t);
        }

        public void Close()
        {
            _selectedIndicator.Visible = false;
            Visible = false;
        }

        private void _exitClicked()
        {
            Close();
        }

        /*
        [DependencyFlag]
        private UIComponentService _componentService;
        [DependencyFlag]
        private IStringRegistry _stringRegistry;
        [DependencyFlag]
        private EventManager _eventManager;
        [DependencyFlag]
        private GameStateService<Pres> _gameStateService;
        [DependencyFlag]
        private UIStateService _uiStateService;
        [DependencyFlag]
        private EntityRegistry<Pres> _entityRegistry;
        [DependencyFlag]
        private CommandQueueService _commandQueueService;
        [DependencyFlag]
        private PositionalMapService<Pres> _positionalMapService;
        [DependencyFlag]
        private PropertyService<Pres> _propertyService;
        [DependencyFlag]
        private SphinxAssetDatabase _assetDatabase;
        [DependencyFlag]
        private WorldMap _worldMap;
        [DependencyFlag]
        private PlayerService<Pres> _playerService;
        [DependencyFlag]
        private PredicateService<Pres> _predicateService;
        [DependencyFlag]
        private SingletonEntityRegistryService<Pres> _singletonService;
        [DependencyFlag]
        private TilemapService _tilemapService;
        [DependencyFlag]
        private DynamicTooltipsService _tooltipsService;
        [DependencyFlag]
        private TooltipDisplayService _tooltipDisplayService;

        private SelectedTilePanelController _controller;

        private Dictionary<ID<StringID>, ButtonController> _usedButtons;
        private Stack<ButtonController> _pooledButtons;
        private MapPosition _selectedPosition;

        private GameObject _selectedTileIndicator;
        private SpriteRenderer _selectedTileRenderer;
        private static Color IndicatorColorA = new Color(1f, 50f / 255f, 0f);
        private static Color IndicatorColorB = new Color(1f, 150f / 255f, 0f);
        private const float IndicatorScaleA = 1.3f;
        private const float IndicatorScaleB = 0.9f;

        public override void OnSetup()
        {
            _usedButtons = new Dictionary<ID<StringID>, ButtonController>();
            _pooledButtons = new Stack<ButtonController>();

            _eventManager.RegisterInternalListener<MapTileClickedEvent>(OnMapTileClicked);
            _eventManager.RegisterInternalListener<UIStateChangedEvent>(OnUIStateChanged);
        }

        public override void PostSetup()
        {
            GameObject panelAsset = _assetDatabase.Get<GameObject>("TileSelectedPanel");
            _controller = GameObject.Instantiate(panelAsset, _componentService.UICanvas.transform).GetComponent<SelectedTilePanelController>();

            GameObject selectedTileIndicatorAsset = _assetDatabase.Get<GameObject>("SelectedIndicator");
            _selectedTileIndicator = GameObject.Instantiate(selectedTileIndicatorAsset);
            _selectedTileRenderer = _selectedTileIndicator.GetComponent<SpriteRenderer>();
            _selectedTileRenderer.sortingOrder = 10;
            _selectedTileIndicator.SetActive(false);

            ButtonController exitButton = _componentService.CreateButton(_controller.BotActionsPanel);
            exitButton.SetText("Exit");
            exitButton.SetOnClicked(Exit);

            _controller.gameObject.SetActive(false);
        }

        private void Exit()
        {
            _uiStateService.SetState(_uiStateService.UIState & ~UIState.SelectedTileScreenOpen);
        }

        private ButtonController GetButton(GameObject parent)
        {
            if (_pooledButtons.Count > 0)
            {
                ButtonController controller = _pooledButtons.Pop();
                controller.transform.SetParent(parent.transform);
                controller.gameObject.SetActive(true);
                return controller;
            }
            return _componentService.CreateButton(parent);
        }

        private void PopulatePanel()
        {
            foreach (ButtonController controller in _usedButtons.Values)
            {
                controller.gameObject.SetActive(false);
                _pooledButtons.Push(controller);
            }
            _usedButtons.Clear();

            _controller.TitleText.SetText(_worldMap.TileData.GetTileName(_selectedPosition));

            int owner = _propertyService.GetOwner(_selectedPosition);
            string ownerText = "Unowned";
            if (owner != -1)
            {
                Entity<Pres> playerEntity = _playerService.GetPlayer(owner);
                PlayerComponent playerComponent = playerEntity.GetComponent<PlayerComponent>();
                ownerText = $"{_stringRegistry.GetString(playerComponent.NameId)}'s";
            }

            string buildingText = "property";
            if (_positionalMapService.QueryOneByComponent<BuildingAttributes>(_selectedPosition, out Entity<Pres> building))
            {
                ArchetypeComponent buildingArchetype = building.GetComponent<ArchetypeComponent>();
                buildingText = _stringRegistry.GetString(buildingArchetype.ArchetypeNameId);
            }

            string tagsText = "";
            if (_worldMap.TileData.AddedTags.TryGetValue(_selectedPosition, out var tags))
            {
                string[] tagStrings = new string[tags.Count];
                int index = 0;
                foreach (var tag in tags)
                {
                    tagStrings[index++] = _stringRegistry.GetString(tag);
                }
                tagsText = string.Join(" ", tagStrings);
            }

            _controller.DescriptionText.SetText($"{ownerText} {buildingText}\n{tagsText}");

            int sourcePlayer = NetManager.GetLocalPlayerId();

            _entityRegistry.Query().AllOf<ActionFlagAttributes, SelectedTileActionPresentationAttributes>().View(entity =>
            {
                ArchetypeComponent archetypeComponent = entity.GetComponent<ArchetypeComponent>();

                if (entity.HasComponent<OwnedByPlayerComponent>())
                {
                    if (!ActionRequirementSystem.CheckOwnership(entity, sourcePlayer))
                        return;
                }

                SelectedTileActionPresentationAttributes presentationAttributes = entity.GetComponent<SelectedTileActionPresentationAttributes>();
                TargetingData mockTargetingData = new TargetingData(presentationAttributes.TargetName, new Target(_selectedPosition));

                if (entity.HasComponent<TargetLocationRequirementsAttributes>())
                {
                    if (!ActionRequirementSystem.CheckTargetLocation(entity,
                        sourcePlayer,
                        mockTargetingData,
                        _predicateService,
                        _singletonService))
                    {
                        return;
                    }
                }

                ButtonController button = GetButton(presentationAttributes.IsBotPanel ? _controller.BotActionsPanel : _controller.TopActionsPanel);
                TargetingData targetingData = new TargetingData(presentationAttributes.TargetName, new Target(_selectedPosition));

                if (!presentationAttributes.Title.IsValid())
                    button.SetText(_stringRegistry.GetString(archetypeComponent.ArchetypeNameId));
                else
                    _tooltipsService.Bind(
                        new BindingContext { Entity = entity, PlayerId = NetManager.GetLocalPlayerId(), TargetingData = targetingData },
                        presentationAttributes.Title,
                        button);

                button.SetOnClicked(() => UseAction(archetypeComponent.ArchetypeNameId, targetingData));

                if (entity.HasComponent<HasTooltipAttributes>())
                {
                    HasTooltipAttributes tooltipAttributes = entity.GetComponent<HasTooltipAttributes>();
                    button.OnMouseOver = () => _tooltipDisplayService.OpenTooltip(button.gameObject, tooltipAttributes.Tooltip, entity, targetingData);
                    button.OnMouseExit = _tooltipDisplayService.CloseTooltip;
                }
                else
                {
                    button.OnMouseExit = null;
                    button.OnMouseOver = null;
                }

                button.transform.SetSiblingIndex((int)entity.Id.ID);
                _usedButtons.Add(archetypeComponent.ArchetypeNameId, button);
            });
        }

        private void UseAction(ID<StringID> action, TargetingData targets)
        {
            _commandQueueService.QueueLocalPlayerCommand(new UseActionCommand(action, targets), UIHelpers.ValidateButton(_usedButtons[action], Exit));
        }

        public override void Tick()
        {
            if ((_uiStateService.UIState & UIState.SelectedTileScreenOpen) == 0) return;

            float t = (1f + Mathf.Sin(Time.time * 2.5f)) * 0.5f;
            _selectedTileRenderer.color = Color.Lerp(IndicatorColorA, IndicatorColorB, t);
            _selectedTileIndicator.transform.localScale = Vector3.one * Mathf.Lerp(IndicatorScaleA, IndicatorScaleB, t);
        }

        private void OnMapTileClicked(MapTileClickedEvent e)
        {
            if ((_uiStateService.UIState & UIState.SelectedTileScreenOpen) != 0 && e.Position == _selectedPosition) return;

            if (_gameStateService.GameState == GameState.RegularPlay)
            {
                if ((_uiStateService.UIState & ~UIState.SelectedTileScreenOpen) == UIState.NothingOpen)
                {
                    _selectedPosition = e.Position;
                    _selectedTileIndicator.transform.position = _tilemapService.OverlayMap.CellToWorld(_selectedPosition.ToVector3Int());
                    PopulatePanel();
                    _uiStateService.SetState(UIState.SelectedTileScreenOpen);
                }
            }
        }

        private void OnUIStateChanged(UIStateChangedEvent e)
        {
            if ((e.OldState & UIState.SelectedTileScreenOpen) == (e.NewState & UIState.SelectedTileScreenOpen)) return;

            if ((e.NewState & UIState.SelectedTileScreenOpen) == 0)
            {
                _controller.gameObject.SetActive(false);
                _selectedTileIndicator.SetActive(false);
                return;
            }
            _controller.gameObject.SetActive(true);
            _selectedTileIndicator.SetActive(true);
        }
        */
    }
}


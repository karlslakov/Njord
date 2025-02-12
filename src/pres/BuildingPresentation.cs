using Godot;
using Unicorn;

namespace Njord
{
    public partial class BuildingAsset : Node2D
    {
        public Texture2D Texture;
        public Texture2D ConstructionIcon;
        public string Text;
        public Label Label;
        public Vector2I Size;
        public EntityId Entity;

        private bool _underConstruction = false;

        public override void _Ready()
        {
            Label = new Label();
            Label.Text = Text;
            Label.AddThemeFontSizeOverride("font_size", 10);
            Label.AddThemeColorOverride("font_color", Colors.White);
            Label.AddThemeConstantOverride("outline_size", 2);
            AddChild(Label);
            CallDeferred("SetLabelPosition");

            NjordGame.Pres.Dirty += OnGameDirty;
            OnGameDirty(NjordGame.Pres);
        }

        private void OnGameDirty(NjordGame game)
        {
            bool underConstruction = game.Registry.HasComponent<UnderConstructionComponent>(Entity);
            if (_underConstruction != underConstruction)
            {
                _underConstruction = underConstruction;
                QueueRedraw();
            }
        }

        public void SetLabelPosition()
        {
            Label.Position = new Vector2(-Label.Size.X / 2, -Size.Y / 4);
        }

        protected override void Dispose(bool disposing)
        {
            NjordGame.Pres.Dirty -= OnGameDirty;
            base.Dispose(disposing);
        }

        public override void _Draw()
        {
            var texSize = Texture.GetSize();

            DrawSetTransform(Vector2.Zero, scale: Size / texSize);
            DrawTexture(Texture, -texSize / 2);

            if (_underConstruction)
            {
                var constructionIconSize = Texture.GetSize();
                DrawSetTransform(Vector2.Zero, scale: Size / constructionIconSize * (0.75f));
                DrawTexture(ConstructionIcon, -constructionIconSize / 2);
            }
           
            /*
            Font font = ThemeDB.FallbackFont;
            int fontSize = 10;
            Vector2 size = font.GetStringSize(Text, fontSize: fontSize);
            DrawString(ThemeDB.FallbackFont, new Vector2(-size.X / 2, texSize.Y / 4), Text, HorizontalAlignment.Center, modulate: Colors.Black, fontSize: fontSize);
            */
        }
    }
    public partial class BuildingPresentation : Node
    {
        private Dictionary<EntityId, BuildingAsset> _buildings = new Dictionary<EntityId, BuildingAsset>();
        private List<EntityId> _destroyedBuildingsScratchpad = new List<EntityId>();

        private MapPresentation _mapPresentation;

        public override void _Ready()
        {
            _mapPresentation = GetNode<MapPresentation>("/root/Main/TileMap");
            NjordGame.Pres.Dirty += OnGameDirty;
        }

        private void OnGameDirty(NjordGame game)
        {
            var view = game.Registry.View<BuildingComponent, BlueprintComponent, MapPositionComponent>();
            _destroyedBuildingsScratchpad.AddRange(_buildings.Keys);

            var strings = game.GetService<PresentationStrings>();
            var icons = game.GetService<BuildingIcons>();

            while (view.NextC(out EntityId entity, out BuildingComponent _, out BlueprintComponent blueprint, out MapPositionComponent mapPositionComponent))
            {
                if (_buildings.ContainsKey(entity))
                {
                    _destroyedBuildingsScratchpad.Remove(entity);
                    continue;
                }
                BuildingAsset building = new BuildingAsset();
                building.Text = strings.GetName(blueprint.BlueprintID);
                building.Texture = icons.GetIcon(blueprint.BlueprintID);
                building.ConstructionIcon = icons.UnderConstructionIcon;
                building.Position = _mapPresentation.MapToLocal(mapPositionComponent.Position);
                building.Size = _mapPresentation.TileSet.TileSize;
                building.Entity = entity;
                AddChild(building);
                _buildings.Add(entity, building);
            }

            foreach (var destroyedBuilding in _destroyedBuildingsScratchpad)
            {
                _buildings[destroyedBuilding].QueueFree();
                _buildings.Remove(destroyedBuilding);
            }
            _destroyedBuildingsScratchpad.Clear();
        }
    }
}

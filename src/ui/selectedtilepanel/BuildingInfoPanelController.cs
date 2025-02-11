using Godot;
using Godot.NativeInterop;
using System.Text;
using Unicorn;

namespace Njord
{
    public partial class BuildingInfoPanelController : Control
    {
        private AssetID _buildng;
        private EntityId _actionEntity;

        private Label _name;
        private Label _description;
        private RichTextLabel _cost;
        private RichTextLabel _income;
        private RichTextLabel _upkeep;
        private Button _build;

        public override void _Ready()
        {
            _name = GetNode<Label>("VBoxContainer/Name");
            _description = GetNode<Label>("VBoxContainer/Desc");
            _cost = GetNode<RichTextLabel>("VBoxContainer/Cost");
            _income = GetNode<RichTextLabel>("VBoxContainer/HBoxContainer/Income");
            _upkeep = GetNode<RichTextLabel>("VBoxContainer/HBoxContainer/Upkeep");
            _build = GetNode<Button>("VBoxContainer/Build");
        }

        public void SetSelectedBuilding(EntityId actionEntity, AssetID building)
        {
            _actionEntity = actionEntity;
            _buildng = building;

            NjordGame game = NjordGame.Pres;
            ResourceTextures textures = game.GetService<ResourceTextures>();

            _name.Text = $"{game.Assets.GetAssetName(building)}";
            _description.Text = "Test Description";

            _cost.Clear();
            _cost.AppendText("[center]");
            _cost.AddText("Cost");
            _cost.Newline();
            bool free = true;
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(game.Registry.GetComponent<CostComponent>(actionEntity).ResourceEntity);
            while (iter.NextC(out _, out var resourceComponent))
            {
                free = false;
                string displayName = game.GetService<PresentationStrings>().GetName(resourceComponent.Resource);
                _cost.AddImage(textures.GetTexture(resourceComponent.Resource), 30, 30, tooltip: displayName);
               // _cost.AddText(displayName);
                _cost.AddText("x");
                _cost.AddText(resourceComponent.Amount.ToOneDecimalPlaceString());
                _cost.Newline();
            }
            if (free)
                _cost.AppendText("Free");
            _cost.Pop();

            using (Pool<ResourceDict>.Use(out var income))
            {
                using (Pool<ResourceDict>.Use(out var upkeep))
                {
                    BuildingsSystem.ProjectIncomeUpkeep(game, building, SelectedTilePanelController.SelectedTile, NjordGame.Pres.LocalPlayer, income, upkeep);

                    _income.Clear();
                    _income.AppendText("[center]");
                    _income.AddText("Income");
                    _income.Newline();
                    foreach (var x in income)
                    {
                        string displayName = game.GetService<PresentationStrings>().GetName(x.Key);
                        //_income.AddText(displayName);
                        _income.AddImage(textures.GetTexture(x.Key), 30, 30, tooltip: displayName);
                        _income.AddText("x");
                        _income.AddText(x.Value.ToOneDecimalPlaceString());
                        _income.Newline();
                    }
                    _income.Pop();

                    _upkeep.Clear();
                    _upkeep.AppendText("[center]");
                    _upkeep.AddText("Upkeep");
                    _upkeep.Newline();
                    foreach (var x in upkeep)
                    {
                        string displayName = game.GetService<PresentationStrings>().GetName(x.Key);
                        _upkeep.AddImage(textures.GetTexture(x.Key), 30, 30, tooltip: displayName);
                        //_upkeep.AddText(displayName);
                        _upkeep.AddText("x");
                        _upkeep.AddText(x.Value.ToOneDecimalPlaceString());
                        _upkeep.Newline();
                    }
                    _upkeep.Pop();
                }
            }

            if (game.Registry.HasComponent<ActionPredicatesComponent>(actionEntity))
            {
                ActionPredicatesComponent actionPredicates = game.Registry.GetComponent<ActionPredicatesComponent>(actionEntity);
                ActionPredicateChildComponent placementPredicate = game.Registry.GetComponent<ActionPredicateChildComponent>(actionPredicates.Head);

                Predicate predicate = game.Assets.GetAsset<Predicate>(placementPredicate.Predicate);

                _build.Disabled = !predicate.Passes(game, game.LocalPlayer, new Optional<ActionTarget>(SelectedTilePanelController.SelectedTile));
            }
            else
            {
                _build.Disabled = false;
            }
            
        }

        public void OnBuildPressed()
        {
            TakeActionCommand command = new TakeActionCommand { Action = _actionEntity, Targets = new ActionTargets(SelectedTilePanelController.SelectedTile) };
            ClientGameRunner.Instance.RunCommand(command);
        }
    }
}

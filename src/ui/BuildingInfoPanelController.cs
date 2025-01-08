using Godot;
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
        private Label _cost;
        private Label _income;
        private Label _upkeep;
        private Button _build;

        StringBuilder sb = new StringBuilder();

        public override void _Ready()
        {
            _name = GetNode<Label>("VBoxContainer/Name");
            _description = GetNode<Label>("VBoxContainer/Desc");
            _cost = GetNode<Label>("VBoxContainer/Cost");
            _income = GetNode<Label>("VBoxContainer/Income");
            _upkeep = GetNode<Label>("VBoxContainer/Upkeep");
            _build = GetNode<Button>("VBoxContainer/Build");
        }

        public void SetSelectedBuilding(EntityId actionEntity, AssetID building)
        {
            _actionEntity = actionEntity;
            _buildng = building;

            NjordGame game = NjordGame.Pres;

            _name.Text = $"{game.Assets.GetAssetName(building)}";
            _description.Text = "Test Description";

            sb.Clear();
            var iter = game.IterateEntityList<ResourceStoreChildComponent>(game.Registry.GetComponent<CostComponent>(actionEntity).ResourceEntity);
            while (iter.NextC(out _, out var resourceComponent))
            {
                sb.AppendLine($"{game.Assets.GetAssetName(resourceComponent.Resource)}x{resourceComponent.Amount.ToOneDecimalPlaceString()}");
            }
            _cost.Text = sb.Length > 0 ?
                "Cost: \n " + sb.ToString()
                : "Free";

            using (Pool<ResourceDict>.Use(out var income))
            {
                using (Pool<ResourceDict>.Use(out var upkeep))
                {
                    BuildingsSystem.ProjectIncomeUpkeep(game, building, SelectedTilePanelController.SelectedTile, NjordGame.Pres.LocalPlayer, income, upkeep);

                    sb.Clear();
                    foreach (var x in income)
                    {
                        sb.AppendLine($"+{game.Assets.GetAssetName(x.Key)}x{x.Value.ToOneDecimalPlaceString()}");
                    }
                    _income.Text = sb.ToString();

                    sb.Clear();
                    foreach (var x in upkeep)
                    {
                        sb.AppendLine($"-{game.Assets.GetAssetName(x.Key)}x{x.Value.ToOneDecimalPlaceString()}");
                    }
                    _upkeep.Text = sb.ToString();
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
            TakeActionCommand command = new TakeActionCommand
            {
                Action = _actionEntity,
                Targets = new ActionTargets(SelectedTilePanelController.SelectedTile)
            };
            NjordGame.Pres.RunCommand(command, NjordGame.Pres.LocalPlayer);
        }
    }
}

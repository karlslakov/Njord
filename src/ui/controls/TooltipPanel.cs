using Godot;
using Unicorn;

namespace Njord
{
    public partial class TooltipPanel : Control
    {
        public RichTextLabel Label { get; private set; }
        public int IconSize = 30;
        public float Width = 200;

        private Font _font;
        private int _fontSize;
        private float _lineSpacing;
        private float _letterHeight;
        private float _imageHeight;

        private float _height;

        public override void _Ready()
        {
            Label = GetNode<RichTextLabel>("Panel/Label");
        }

        public void Begin()
        {
            _font = Label.GetThemeFont("normal__font");
            _fontSize = Label.GetThemeFontSize("normal__font_size");
            _lineSpacing = Label.GetThemeConstant("line_separation");
            _letterHeight = _font.GetHeight(_fontSize) + _lineSpacing;
            _imageHeight = IconSize + _lineSpacing;
            
            _height = 0;
            Label.Clear();
        }

        public void Center()
        {
            Label.AppendText("[center]");
        }

        public void Title(string title)
        {
            Label.Clear();
            Center();
            Label.AddText(title);
            Label.Pop();
            Label.Newline();
            _height += _letterHeight;
        }

        public void Desc(string desc, Color color, bool italics, int fontDiff = 3)
        {
            Center();
            Label.PushColor(color);
            if (italics)
                Label.PushItalics();
            Label.PushFontSize(_fontSize - fontDiff);
            Label.AddText(desc);
            Label.Pop();
            if (italics)
                Label.Pop();
            Label.Pop();
            Label.Pop();
            Label.Newline();
            _height += _letterHeight;
        }

        public void Cost(EntityId resourceEntity)
        {
            NjordGame game = NjordGame.Pres;
            PresentationStrings strings = game.GetService<PresentationStrings>();
            ResourceTextures textures = game.GetService<ResourceTextures>();

            Fix64 totalCost = Fix64.Zero;
            Fix64 costToBuyRemaining = Fix64.Zero;

            Center();
            using (Pool<List<KeyValuePair<AssetID, Fix64>>>.Use(out var cost))
            {
                using (Pool<ResourceDict>.Use(out var resources))
                {
                    ResourceUtils.AccumulateResources(game, PlayerSystem.GetPlayerComponent(game, game.LocalPlayer).ResourceEntity, resources);

                    var iter = game.IterateEntityList<ResourceStoreChildComponent>(resourceEntity);
                    while (iter.NextC(out _, out var resourceComponent))
                    {
                        cost.Add(new KeyValuePair<AssetID, Fix64>(resourceComponent.Resource, resourceComponent.Amount));
                        totalCost += MarketSystem.GetPrice(game, resourceComponent.Resource, resourceComponent.Amount);
                    }

                    if (cost.Count == 0)
                    {
                        Label.PushColor(Colors.Green);
                        Label.AddText("Free");
                        Label.Pop();
                        Label.Newline();
                        _height += _letterHeight;
                    }
                    else
                    {
                        Label.PushTable(cost.Count);
                        foreach (var kvp in cost)
                        {
                            Label.PushCell();
                            string displayName = strings.GetName(kvp.Key);
                            Label.AddImage(textures.GetTexture(kvp.Key), IconSize, IconSize, tooltip: displayName);

                            NjordResource resource = game.Assets.GetAsset<NjordResource>(kvp.Key);
                            if ((resource.Flags & ResourceFlags.Stockable) != 0)
                            {
                                Fix64 has = resources[kvp.Key];
                                if (has >= kvp.Value)
                                {
                                    has = kvp.Value;
                                    Label.PushColor(Colors.Green);
                                }
                                else
                                {
                                    Label.PushColor(Colors.Red);
                                    costToBuyRemaining += MarketSystem.GetPrice(game, kvp.Key, (kvp.Value - has));
                                }

                                Label.AddText(has.IntOrOneDecimal());
                                Label.AddText("/");
                                Label.AddText(kvp.Value.IntOrOneDecimal());
                                Label.Pop();
                            }
                            else
                            {
                                costToBuyRemaining += MarketSystem.GetPrice(game, kvp.Key, kvp.Value);
                                Label.AddText("x");
                                Label.AddText(kvp.Value.IntOrOneDecimal());
                            }
                            Label.Pop();
                        }
                        _height += _imageHeight;
                        Label.PopAll();
                        Label.Newline();
                    }
                }
            }

            Desc("Total cost: " + totalCost.ToCurrencyString(), Colors.SlateGray, false);
            Desc("Cost to buy remaining: " + costToBuyRemaining.ToCurrencyString(), Colors.SlateGray, false, 4);
        }

        public void UpkeepIncome(AssetID building)
        {
            NjordGame game = NjordGame.Pres;
            PresentationStrings strings = game.GetService<PresentationStrings>();
            ResourceTextures textures = game.GetService<ResourceTextures>();

            Fix64 projectedProfit = Fix64.Zero;

            Center();
            using (Pool<ResourceDict>.Use(out var income))
            {
                using (Pool<ResourceDict>.Use(out var upkeep))
                {
                    BuildingsSystem.ProjectIncomeUpkeep(game, building, SelectedTilePanelController.SelectedTile, NjordGame.Pres.LocalPlayer, income, upkeep);

                    Label.PushTable(2);

                    var incomeIter = income.GetEnumerator();
                    var upkeepIter = upkeep.GetEnumerator();

                    for (int i = 0; i < Math.Max(income.Count, upkeep.Count); i++)
                    {
                        if (incomeIter.MoveNext())
                        {
                            var kvp = incomeIter.Current;
                            projectedProfit += MarketSystem.GetPrice(game, kvp.Key, kvp.Value);
                            string displayName = strings.GetName(kvp.Key);
                            Label.PushCell();
                            Label.PushColor(Colors.Green);
                            Label.AddText("+");
                            Label.AddText(kvp.Value.IntOrOneDecimal());
                            Label.AddText("x");
                            Label.Pop();
                            Label.AddImage(textures.GetTexture(kvp.Key), IconSize, IconSize, tooltip: displayName);
                            Label.Pop();
                        }
                        else
                        {
                            Label.PushCell();
                            Label.Pop();
                        }
                        if (upkeepIter.MoveNext())
                        {
                            var kvp = upkeepIter.Current;
                            projectedProfit -= MarketSystem.GetPrice(game, kvp.Key, kvp.Value);
                            string displayName = game.GetService<PresentationStrings>().GetName(kvp.Key);
                            Label.PushCell();
                            Label.PushColor(Colors.Red);
                            Label.AddText("-");
                            Label.AddText(kvp.Value.IntOrOneDecimal());
                            Label.AddText("x");
                            Label.Pop();
                            Label.AddImage(textures.GetTexture(kvp.Key), IconSize, IconSize, tooltip: displayName);
                            Label.Pop();
                        }
                        else
                        {
                            Label.PushCell();
                            Label.Pop();
                        }
                        _height += _imageHeight;
                    }
                    Label.Pop();
                }
            }
            Desc("Projected profit/turn: " + projectedProfit.ToCurrencyString(), Colors.SlateGray, false);

            Label.Pop();
        }

        public void Finish()
        {
            SetSize(new Vector2(Width, _height / 2)); // i'm sorry god. related to fitcontent
            Visible = true;
        }
    }
}

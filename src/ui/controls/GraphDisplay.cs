using Godot;
using Unicorn;

namespace Njord
{
    public static class RectExtensions
    {
        public static Vector2 TopLeft(this Rect2 rect)
        {
            return rect.Position;
        }
        public static Vector2 TopRight(this Rect2 rect)
        {
            return rect.Position + new Vector2(rect.Size.X, 0);
        }
        public static Vector2 BotLeft(this Rect2 rect)
        {
            return rect.Position + new Vector2(0, rect.Size.Y);
        }
        public static Vector2 BotRight(this Rect2 rect)
        {
            return rect.End;
        }
        public static float Left(this Rect2 rect) => rect.Position.X;
        public static float Right(this Rect2 rect) => rect.End.X;
        public static float Top(this Rect2 rect) => rect.Position.X;
        public static float Bottom(this Rect2 rect) => rect.End.X;
    }


    public partial class GraphDisplay : Control
    {
        public partial class GraphInternal : Control
        {
            public GraphDisplay _parent;
            private List<(Vector2, Vector2, uint)> _lines = new List<(Vector2, Vector2, uint)>();
            private int _numRounds = 0;
            private Rect2 _graphRect;

            private bool _hovering = false;
            private uint _hoveringId = 0;
            private Vector2 _hoveringPos;
            private int _hoveringRound = 0;
            private bool _showHoverTooltip = false;

            public void Highlight(uint id)
            {
                _hovering = true;
                _hoveringId = id;
                _showHoverTooltip = false;
                QueueRedraw();
            }
            public void StopHighlighting()
            {
                _hovering = false;
                QueueRedraw();
            }

            public override void _GuiInput(InputEvent @event)
            {
                if (@event is InputEventMouseMotion motion)
                {
                    Vector2 mousePos = motion.Position;
                    float relativeXPos = (mousePos.X - _graphRect.Position.X) / _graphRect.Size.X;
                    if (relativeXPos < 0 || relativeXPos > 1)
                    {
                        if (_hovering)
                            QueueRedraw();
                        _hovering = false;
                        return;
                    }

                    _hoveringRound = (int)Math.Round(relativeXPos * _numRounds);

                    foreach (var (a, b, id) in _lines)
                    {
                        Vector2 line = b - a;
                        float lineDist = line.Length();
                        Vector2 dir = line / lineDist;
                        Vector2 x = b - mousePos;
                        float along = x.Dot(dir);
                        float towards = x.Dot(dir.Orthogonal());

                        if (Math.Abs(towards) < 5 && along > -5 && along < lineDist + 5)
                        {
                            if (!_hovering || _hoveringId != id || _hoveringPos != mousePos || !_showHoverTooltip)
                                QueueRedraw();
                            _hovering = true;
                            _showHoverTooltip = true;
                            _hoveringPos = mousePos;    
                            _hoveringId = id;
                            return;
                        }
                    }

                    if (_hovering)
                        QueueRedraw();
                    _showHoverTooltip = false;
                    _hovering = false;
                }
            }

            public override void _Draw()
            {
                float genericPadding = 5f;
                float rightPadding = 50f;
                float leftPadding = 30f;

                Font font = GetThemeDefaultFont();
                Vector2 xAxisSize = font.GetStringSize(_parent.xAxis);
                Vector2 yAxisSize = font.GetStringSize(_parent.yAxis);

                float yAxisXpos = leftPadding + genericPadding * 2 + yAxisSize.X;
                float xAxisYPos = Size.Y - genericPadding * 2 - xAxisSize.Y;
                Vector2 botLeft = new Vector2(yAxisXpos, xAxisYPos);

                DrawString(font, new Vector2(Size.X / 2 - xAxisSize.X / 2, Size.Y - genericPadding), _parent.xAxis);
                DrawString(font, new Vector2(genericPadding, Size.Y / 2), _parent.yAxis);

                DrawLine(botLeft, new Vector2(Size.X - genericPadding - rightPadding, xAxisYPos), Colors.WhiteSmoke);
                DrawLine(botLeft, new Vector2(yAxisXpos, genericPadding), Colors.WhiteSmoke);

                _graphRect = new Rect2(botLeft, Size - new Vector2(yAxisXpos + rightPadding, Size.Y - xAxisYPos));
                Vector2 iconSize = new Vector2(16, 16);
                int fontSize = 12;


                
                float max = 0f;
                foreach (var kvp in _parent._prices)
                {
                    if (!_parent._selected.Contains(kvp.Key))
                        continue;
                    if (kvp.Value.Count == 0)
                        continue;
                    foreach (var price in kvp.Value)
                        max = Math.Max(max, (float)price);
                }

                float scale = max * 1.2f;
                int xScale = 0;

                _lines.Clear();
                foreach (var kvp in _parent._prices)
                {
                    if (!_parent._selected.Contains(kvp.Key))
                        continue;
                    if (kvp.Value.Count == 0)
                        continue;
                    xScale = Math.Max(xScale, kvp.Value.Count - 1);
                    float delta = 1.0f / (kvp.Value.Count - 1);
                    var legend = _parent._legend[kvp.Key];
                    Color color = _hovering ?
                        _hoveringId == kvp.Key ? legend.Color : legend.Color.Darkened(0.5f).Lerp(Colors.Transparent, 0.8f)
                        : legend.Color;
                    float width = _hovering ?
                        _hoveringId == kvp.Key ? 3 : 0.7f
                        : 0.7f;
                    const float circleSize = 3.5f;
                    bool showPrices = _hovering && _hoveringId == kvp.Key;

                    Vector2 last = default;
                    Fix64 lastPrice = kvp.Value[0];
                    for (int i = 0; i < kvp.Value.Count; i++)
                    {
                        Vector2 next = new Vector2(i * delta, -(float)kvp.Value[i] / scale);
                        Vector2 absoluteNext = _graphRect.Position + next * _graphRect.Size;
                        DrawCircle(absoluteNext, circleSize, color);
                        if (i > 0)
                        {
                            Vector2 absoluteLast = _graphRect.Position + last * _graphRect.Size;
                            _lines.Add((absoluteLast, absoluteNext, kvp.Key));
                            DrawLine(absoluteLast, absoluteNext, color, width, true);
                        }                        
                        lastPrice = kvp.Value[i];
                        last = next;
                    }
                    if (showPrices)
                    {
                        for (int i = 0; i < kvp.Value.Count; i++)
                        {
                            Vector2 pos = new Vector2(i * delta, -(float)kvp.Value[i] / scale);
                            Vector2 absolutePos = _graphRect.Position + pos * _graphRect.Size;
                            string s = kvp.Value[i].ToCurrencyString();
                            int fsize = fontSize + 3;
                            Vector2 size = font.GetStringSize(s, fontSize: fsize);

                            if (i < kvp.Value.Count - 1 && kvp.Value[i + 1] > kvp.Value[i])
                                absolutePos.Y += size.Y * 0.75f;
                            else
                                absolutePos.Y -= size.Y / 4;

                            //DrawRect(new Rect2(absolutePos - new Vector2(0, size.Y), size), Colors.Black);
                            DrawString(font, absolutePos, s, fontSize: fsize, modulate:Colors.White);
                            //DrawStringOutline(font, absolutePos, s, fontSize: fsize, modulate:Colors.Black);
                        }
                    }
                    

                    string str = lastPrice.ToCurrencyString();
                    Vector2 strSize = font.GetStringSize(str, fontSize: fontSize);
                    DrawTextureRect(legend.Icon, new Rect2(_graphRect.Position + last * _graphRect.Size - iconSize / 2, iconSize), false);
                    //DrawString(font, _graphRect.Position + last * _graphRect.Size + new Vector2(iconSize.X / 2, strSize.Y / 4), str, fontSize: fontSize, modulate: legend.Color);
                }

                _numRounds = xScale;


                float yTickDelta = Math.Max(Mathf.Ceil(scale / 50) * 5, 1);
                for (float val = 0; val <= scale;  val += yTickDelta)
                {
                    Vector2 center = botLeft - new Vector2(0, val / scale) * _graphRect.Size.Y;
                    DrawLine(center - new Vector2(5, 0), center + new Vector2(5, 0), Colors.White);
                    string s = val.ToString() + "$";
                    Vector2 strSize = font.GetStringSize(s, fontSize: fontSize - 2);
                    DrawString(font, center - new Vector2(5 + strSize.X, -strSize.Y / 4), s, fontSize: fontSize - 2);
                }

                int xTickDelta = 1;
                for (int val = 0; val <= xScale; val += xTickDelta)
                {
                    Vector2 center = botLeft + new Vector2((float)val / (float)xScale, 0) * _graphRect.Size.X;
                    DrawLine(center - new Vector2(0, 5), center + new Vector2(0, 5), Colors.White);
                    string s = (val + 1).ToString();
                    Vector2 strSize = font.GetStringSize(s, fontSize: fontSize - 2);
                    DrawString(font, center + new Vector2(-strSize.X / 4,  5 + strSize.Y), s, fontSize: fontSize - 2);
                }

                if (_hovering && _showHoverTooltip)
                {
                    var legend = _parent._legend[_hoveringId];
                    Vector2 pos = _hoveringPos - new Vector2(0, iconSize.Y);
                    DrawTextureRect(legend.Icon, new Rect2(pos, iconSize), false);
                    var s = _parent._prices.Get(_hoveringId)[_hoveringRound].ToCurrencyString();
                    Vector2 stringSize = font.GetStringSize(s, fontSize: fontSize - 2);
                    DrawString(font, pos + new Vector2(iconSize.X, stringSize.Y), s, fontSize: fontSize - 2);
                }
                
            }
        }

        public struct LegendElement
        {
            public Texture2D Icon;
            public string Name;
            public Color Color;
        }

        private ListDict<uint, Fix64> _prices = new ListDict<uint, Fix64>();
        private Dictionary<uint, LegendElement> _legend = new Dictionary<uint, LegendElement>();
        private Dictionary<uint, CheckBox> _checkBoxes = new Dictionary<uint, CheckBox>();
        private HashSet<uint> _selected = new HashSet<uint>();
        private GridContainer _legendDisplay;
        private GraphInternal _graphInternal;

        private string xAxis, yAxis;


        public override void _Ready()
        {
            _legendDisplay = GetNode<GridContainer>("Legend");

            _graphInternal = new GraphInternal();
            _graphInternal._parent = this;
            _graphInternal.SetAnchorsPreset(LayoutPreset.FullRect);
            _graphInternal.OffsetBottom = -_legendDisplay.Size.Y;
            AddChild(_graphInternal);
        }

        public void AddToLegend(uint id, LegendElement legend)
        {
            _legend.Add(id, legend);

            CheckBox check = new CheckBox();
            check.Text = legend.Name;
            check.Icon = legend.Icon;
            check.ExpandIcon = true;
            check.Scale = new Vector2(0.5f, 0.5f);
            check.ButtonPressed = true;
            check.MouseEntered += () => Entered(id);
            check.MouseExited += () => Exited(id);
            check.Toggled += (bool toggled) => Toggled(id, toggled);
            check.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            check.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            check.AddThemeColorOverride("font_outline_color", legend.Color);
            check.AddThemeConstantOverride("outline_size", 5);
            _selected.Add(id);
            _legendDisplay.AddChild(check);
            _checkBoxes.Add(id, check);
        }

        private void Entered(uint id)
        {
            _graphInternal.Highlight(id);
        }
        private void Exited(uint id)
        {
            _graphInternal.StopHighlighting();
        }
        private void Toggled(uint id, bool toggled)
        {
            if (toggled)
                _selected.Add(id);
            else
                _selected.Remove(id);
            _graphInternal.QueueRedraw();
        }

        public void UnselectAllPressed()
        {
            foreach (var check in _checkBoxes.Values)
                check.ButtonPressed = false;
        }

        public void SelectAllPressed()
        {
            foreach (var check in _checkBoxes.Values)
                check.ButtonPressed = true;
        }

        public void SetAxes(string x, string y)
        {
            xAxis = x;
            yAxis = y;
        }

        public void Clear()
        {
            _prices.Clear();
        }

        public void Add(uint key, Fix64 price)
        {
            _prices.Add(key, price);
        }

        public void FinishUpdating()
        {
            foreach (var kvp in _prices)
            {
                kvp.Value.Reverse();
            }
            _graphInternal.QueueRedraw();
        }
    }
}

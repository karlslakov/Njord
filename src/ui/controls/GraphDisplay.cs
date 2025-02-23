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
                            if (!_hovering || _hoveringId != id || _hoveringPos != mousePos)
                                QueueRedraw();
                            _hovering = true;
                            _hoveringPos = mousePos;    
                            _hoveringId = id;
                            return;
                        }
                    }

                    if (_hovering)
                        QueueRedraw();
                    _hovering = false;
                }
            }

            public override void _Draw()
            {
                float genericPadding = 5f;
                float rightPadding = 50f;
                float leftPadding = 20f;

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
                int fontSize = 10;

                float scale = (float)_parent._max * 1.2f;
                int xScale = 0;

                _lines.Clear();
                foreach (var kvp in _parent._prices)
                {
                    if (kvp.Value.Count == 0)
                        continue;
                    xScale = Math.Max(xScale, kvp.Value.Count - 1);
                    float delta = 1.0f / (kvp.Value.Count - 1);
                    var legend = _parent._legend[kvp.Key];
                    Color color = _hovering ?
                        _hoveringId == kvp.Key ? legend.Color : legend.Color.Darkened(0.5f).Lerp(Colors.Transparent, 0.5f)
                        : legend.Color;
                    float width = _hovering ?
                        _hoveringId == kvp.Key ? 3 : 0.4f
                        : 0.7f;

                    Vector2 last = new Vector2(0, -(float)kvp.Value[0] / scale);
                    Fix64 lastPrice = kvp.Value[0];
                    for (int i = 1; i < kvp.Value.Count; i++)
                    {
                        Vector2 next = new Vector2(i * delta, -(float)kvp.Value[i] / scale);
                        Vector2 absoluteLast = _graphRect.Position + last * _graphRect.Size;
                        Vector2 absoluteNext = _graphRect.Position + next * _graphRect.Size;
                        _lines.Add((absoluteLast, absoluteNext, kvp.Key));
                        DrawLine(absoluteLast, absoluteNext, color, width, true);
                        lastPrice = kvp.Value[i];
                        last = next;
                    }

                    string str = lastPrice.ToCurrencyString();
                    Vector2 strSize = font.GetStringSize(str, fontSize: fontSize);
                    DrawTextureRect(legend.Icon, new Rect2(_graphRect.Position + last * _graphRect.Size - iconSize / 2, iconSize), false);
                    DrawString(font, _graphRect.Position + last * _graphRect.Size + new Vector2(iconSize.X / 2, strSize.Y / 4), str, fontSize: fontSize, modulate: legend.Color);
                }

                _numRounds = xScale;


                float yTickDelta = Mathf.Ceil(scale / 50) * 5;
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

                if (_hovering)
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
        private Fix64 _max;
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

            Button button = new Button();
            button.Text = legend.Name;
            button.Icon = legend.Icon;
            button.ExpandIcon = true;
            button.Scale = new Vector2(0.5f, 0.5f);
            button.MouseEntered += () => Entered(id);
            button.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.AddThemeColorOverride("font_outline_color", legend.Color);
            button.AddThemeConstantOverride("outline_size", 5);
            _legendDisplay.AddChild(button);
        }

        private void Entered(uint id)
        {

        }

        public void SetAxes(string x, string y)
        {
            xAxis = x;
            yAxis = y;
        }

        public void Clear()
        {
            _max = Fix64.MinValue;
            _prices.Clear();
        }

        public void Add(uint key, Fix64 price)
        {
            if (price > _max)
                _max = price;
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

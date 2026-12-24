using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MeifengWubi.Ui;

// 分组名按正常字号横向换行。选中的用主题红加粗，名称完整显示
internal sealed class QuickAddGroupBoard : Canvas
{
    public QuickAddGroupBoard()
    {
        Background = Brushes.Transparent;
    }

    public event Action<int>? Selected;
    public double ContentHeight { get; private set; } = 22;

    private readonly List<TextBlock> _labels = [];
    private readonly List<int> _indexes = [];
    private int _selected;
    private double _boardWidth = 400;
    private const double RowHeight = 20;
    private const double SpacingX = 12;
    private const double SpacingY = 6;

    public void Reload(IReadOnlyList<string> titles, int selected, double width)
    {
        Children.Clear();
        _labels.Clear();
        _indexes.Clear();
        _selected = selected;
        _boardWidth = Math.Max(width, 80);
        for (var i = 0; i < titles.Count; i++)
        {
            var index = i;
            var label = new TextBlock
            {
                Text = titles[i],
                FontSize = 13,
                Cursor = Cursors.Hand,
                TextWrapping = TextWrapping.NoWrap
            };
            label.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                Selected?.Invoke(index);
            };
            _labels.Add(label);
            _indexes.Add(index);
            Children.Add(label);
        }
        ApplyStyle();
        LayoutNames();
    }

    public void SetSelected(int index)
    {
        _selected = index;
        ApplyStyle();
    }

    private void ApplyStyle()
    {
        for (var i = 0; i < _labels.Count; i++)
        {
            var on = _indexes[i] == _selected;
            _labels[i].FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
            if (on) _labels[i].Foreground = QuickAddTheme.CoralBrush;
            else _labels[i].SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorSecondaryBrush");
        }
    }

    private void LayoutNames()
    {
        var x = 0.0;
        var y = 0.0;
        for (var i = 0; i < _labels.Count; i++)
        {
            var label = _labels[i];
            // 按半粗体量宽度，选中前后都不会裁字
            var previous = label.FontWeight;
            label.FontWeight = FontWeights.SemiBold;
            label.Measure(new Size(_boardWidth, RowHeight));
            var width = Math.Min(Math.Max(Math.Ceiling(label.DesiredSize.Width) + 1, 12), _boardWidth);
            label.FontWeight = previous;
            if (x > 0 && x + width > _boardWidth)
            {
                x = 0;
                y += RowHeight + SpacingY;
            }
            label.Width = width;
            label.Height = RowHeight;
            SetLeft(label, x);
            SetTop(label, y);
            x += width + SpacingX;
        }
        ContentHeight = _labels.Count == 0 ? 0 : y + RowHeight;
        Width = _boardWidth;
        Height = Math.Max(ContentHeight, 1);
        ApplyStyle();
    }
}

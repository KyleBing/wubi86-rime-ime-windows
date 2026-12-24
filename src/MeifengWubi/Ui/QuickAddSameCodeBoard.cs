using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Meifeng.Core.Lexicon;

namespace MeifengWubi.Ui;

internal enum QuickAddChipKind { Peer, NewWord, MoveToEnd }

// 同码词横向换行。点现有词插到它前面，拖动新词时用虚线框占位
internal sealed class QuickAddSameCodeBoard : Canvas
{
    public QuickAddSameCodeBoard()
    {
        Background = Brushes.Transparent;
        Focusable = false;
    }

    public event Action<int>? ChooseInsertIndex;
    public event Action<int>? PreviewInsertIndex;
    public double ContentHeight { get; private set; } = 40;

    private readonly List<QuickAddChipItem> _items = [];
    private readonly List<Border> _chips = [];
    private List<SameCodePeer> _peers = [];
    private string _newText = "";
    private int _insertIndex;
    private int _step = 5;
    private double _boardWidth = 400;
    private bool _dragging;
    private int _dragOriginIndex;
    private int? _dragHoverIndex;
    private Border? _overlay;
    private Rectangle? _placeholder;
    private Point _dragGrab;
    private Point _pressAt;
    private int _pressChip = -1;

    private const double ChipHeight = 26;
    private const double SpacingX = 6;
    private const double SpacingY = 6;
    private const double Pad = 4;

    public void Reload(IReadOnlyList<SameCodePeer> peers, string newText, int insertIndex, int step, double width)
    {
        if (_dragging) return;
        _peers = peers.ToList();
        _newText = newText;
        _insertIndex = insertIndex;
        _step = step;
        _boardWidth = Math.Max(width, 80);
        RebuildSlots();
    }

    private void RebuildSlots()
    {
        var weights = _peers.Select(p => p.Weight).ToList();
        Children.Clear();
        _items.Clear();
        _chips.Clear();
        if (weights.Count == 0)
        {
            ContentHeight = 0;
            Width = _boardWidth;
            Height = 1;
            return;
        }
        var weight = CandidateRankWeight.Inserted(_insertIndex, weights, _step);
        var actual = CandidateRankWeight.IndexFor(weight, weights);
        var limit = Math.Min(_peers.Count, 40);
        var fresh = new QuickAddChipItem(_newText.Length == 0 ? "新词" : _newText, QuickAddChipKind.NewWord, -1);
        if (actual >= limit)
        {
            for (var i = 0; i < limit; i++) _items.Add(new QuickAddChipItem(_peers[i].Text, QuickAddChipKind.Peer, i));
            _items.Add(fresh);
        }
        else
        {
            for (var i = 0; i <= limit; i++)
            {
                if (i == actual) _items.Add(fresh);
                if (i < limit) _items.Add(new QuickAddChipItem(_peers[i].Text, QuickAddChipKind.Peer, i));
            }
        }
        if (actual < _peers.Count) _items.Add(new QuickAddChipItem("末", QuickAddChipKind.MoveToEnd, _peers.Count));
        foreach (var item in _items)
        {
            var chip = MakeChip(item);
            _chips.Add(chip);
            Children.Add(chip);
        }
        LayoutChips();
        if (_dragging)
        {
            HideNewWordChip();
            PlacePlaceholder();
            if (_placeholder != null && !Children.Contains(_placeholder)) Children.Add(_placeholder);
            if (_overlay != null && !Children.Contains(_overlay)) Children.Add(_overlay);
        }
    }

    private void LayoutChips()
    {
        var maxWidth = _boardWidth;
        var x = Pad;
        var y = 6.0;
        var rowHeight = 0.0;
        foreach (var chip in _chips)
        {
            chip.Measure(new Size(maxWidth - 8, ChipHeight));
            var width = Math.Min(Math.Max(Math.Ceiling(chip.DesiredSize.Width), 36), maxWidth - 8);
            chip.Width = width;
            chip.Height = ChipHeight;
            if (x > Pad && x + width > maxWidth - Pad)
            {
                x = Pad;
                y += rowHeight + SpacingY;
                rowHeight = 0;
            }
            SetLeft(chip, x);
            SetTop(chip, y);
            x += width + SpacingX;
            rowHeight = Math.Max(rowHeight, ChipHeight);
        }
        ContentHeight = _chips.Count == 0 ? 0 : y + rowHeight + 6;
        Width = maxWidth;
        Height = Math.Max(ContentHeight, 1);
    }

    private Border MakeChip(QuickAddChipItem item)
    {
        var text = new TextBlock
        {
            Text = item.Title,
            FontSize = 13,
            FontWeight = FontWeights.Medium,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextTrimming = TextTrimming.None
        };
        var chip = new Border
        {
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 0, 8, 0),
            Child = text,
            Cursor = item.Kind == QuickAddChipKind.NewWord ? Cursors.SizeAll : Cursors.Hand,
            Tag = item,
            SnapsToDevicePixels = true
        };
        PaintChip(chip, text, item);
        return chip;
    }

    // 新词用主题红底白字；同码词灰底，末尾格略浅
    private static void PaintChip(Border chip, TextBlock text, QuickAddChipItem item)
    {
        var dark = SkinMedia.SystemIsDark;
        switch (item.Kind)
        {
            case QuickAddChipKind.NewWord:
                chip.Background = QuickAddTheme.CoralBrush;
                chip.BorderThickness = new Thickness(0);
                text.Foreground = QuickAddTheme.WhiteBrush;
                break;
            case QuickAddChipKind.MoveToEnd:
                chip.Background = Frozen(dark ? Color.FromRgb(0x3D, 0x3D, 0x42) : Color.FromRgb(0xEB, 0xEB, 0xF0));
                chip.BorderBrush = Frozen(dark ? Color.FromRgb(0x7A, 0x7A, 0x80) : Color.FromRgb(0xAD, 0xAD, 0xB5));
                chip.BorderThickness = new Thickness(1);
                text.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
                break;
            default:
                chip.Background = Frozen(dark ? Color.FromRgb(0x52, 0x52, 0x57) : Color.FromRgb(0xDB, 0xDB, 0xE0));
                chip.BorderBrush = Frozen(dark ? Color.FromRgb(0x7A, 0x7A, 0x80) : Color.FromRgb(0xAD, 0xAD, 0xB5));
                chip.BorderThickness = new Thickness(1);
                text.SetResourceReference(TextBlock.ForegroundProperty, "TextFillColorPrimaryBrush");
                break;
        }
    }

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var start = e.GetPosition(this);
        _pressChip = ChipIndexAt(start);
        _pressAt = start;
        if (_pressChip < 0) return;
        CaptureMouse();
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_pressChip < 0 || !IsMouseCaptured) return;
        var point = e.GetPosition(this);
        if (!_dragging)
        {
            if (_items[_pressChip].Kind != QuickAddChipKind.NewWord) return;
            if ((point - _pressAt).Length < 4) return;
            BeginDrag(_pressChip, _pressAt);
        }
        UpdateDrag(point);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_pressChip < 0) return;
        var index = _pressChip;
        _pressChip = -1;
        if (_dragging)
        {
            FinishDrag(commit: true);
        }
        else if (_items.Count > index)
        {
            HandleClick(_items[index]);
        }
        if (IsMouseCaptured) ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_dragging) FinishDrag(commit: false);
        _pressChip = -1;
    }

    public bool CancelDrag()
    {
        if (!_dragging) return false;
        FinishDrag(commit: false);
        if (IsMouseCaptured) ReleaseMouseCapture();
        _pressChip = -1;
        return true;
    }

    private void HandleClick(QuickAddChipItem item)
    {
        switch (item.Kind)
        {
            case QuickAddChipKind.Peer:
                ChooseInsertIndex?.Invoke(item.PeerIndex);
                break;
            case QuickAddChipKind.MoveToEnd:
                ChooseInsertIndex?.Invoke(_peers.Count);
                break;
        }
    }

    private void BeginDrag(int index, Point point)
    {
        _dragging = true;
        _dragOriginIndex = _insertIndex;
        _dragHoverIndex = _insertIndex;
        var chip = _chips[index];
        _dragGrab = new Point(point.X - GetLeft(chip), point.Y - GetTop(chip));
        var ghost = MakeChip(new QuickAddChipItem(chip.Tag is QuickAddChipItem item ? item.Title : "新词", QuickAddChipKind.NewWord, -1));
        ghost.Width = chip.ActualWidth > 0 ? chip.ActualWidth : chip.Width;
        ghost.Height = ChipHeight;
        ghost.Effect = new System.Windows.Media.Effects.DropShadowEffect
        {
            BlurRadius = 8,
            ShadowDepth = 2,
            Opacity = 0.28,
            Color = Colors.Black
        };
        SetLeft(ghost, GetLeft(chip));
        SetTop(ghost, GetTop(chip));
        _overlay = ghost;
        Children.Add(ghost);
        _placeholder = new Rectangle
        {
            Width = ghost.Width,
            Height = ChipHeight,
            RadiusX = 5,
            RadiusY = 5,
            Fill = QuickAddTheme.CoralSoftBrush,
            Stroke = QuickAddTheme.CoralBrush,
            StrokeThickness = 1.5,
            StrokeDashArray = [3, 2],
            IsHitTestVisible = false
        };
        Children.Add(_placeholder);
        HideNewWordChip();
    }

    private void UpdateDrag(Point point)
    {
        if (!_dragging || _overlay == null) return;
        SetLeft(_overlay, point.X - _dragGrab.X);
        SetTop(_overlay, point.Y - _dragGrab.Y);
        var target = TargetInsertIndex(point);
        MovePreview(target);
        PlacePlaceholder();
        SetLeft(_overlay, point.X - _dragGrab.X);
        SetTop(_overlay, point.Y - _dragGrab.Y);
        if (!Children.Contains(_overlay)) Children.Add(_overlay);
    }

    private void MovePreview(int index)
    {
        if (index == _insertIndex) return;
        var weights = _peers.Select(p => p.Weight).ToList();
        if (weights.Count == 0) return;
        var nextPlace = CandidateRankWeight.IndexFor(CandidateRankWeight.Inserted(index, weights, _step), weights);
        var currentPlace = CandidateRankWeight.IndexFor(CandidateRankWeight.Inserted(_insertIndex, weights, _step), weights);
        // 权重相同的一段不能插到中间，名次没变就先别重排
        if (nextPlace == currentPlace) return;
        _insertIndex = index;
        _dragHoverIndex = index;
        PreviewInsertIndex?.Invoke(index);
        RebuildSlots();
    }

    private void HideNewWordChip()
    {
        for (var i = 0; i < _items.Count && i < _chips.Count; i++)
        {
            if (_items[i].Kind == QuickAddChipKind.NewWord) _chips[i].Opacity = 0;
        }
    }

    private void PlacePlaceholder()
    {
        if (_placeholder == null) return;
        var chip = _chips.Where((c, i) => i < _items.Count && _items[i].Kind == QuickAddChipKind.NewWord).FirstOrDefault();
        if (chip == null)
        {
            _placeholder.Visibility = Visibility.Collapsed;
            return;
        }
        _placeholder.Visibility = Visibility.Visible;
        _placeholder.Width = chip.Width;
        _placeholder.Height = ChipHeight;
        SetLeft(_placeholder, GetLeft(chip));
        SetTop(_placeholder, GetTop(chip));
    }

    // 落在哪条词上，新词就插到它前面
    private int TargetInsertIndex(Point point)
    {
        if (_chips.Count == 0) return _insertIndex;
        var first = _chips[0];
        if (point.Y < GetTop(first) - 4) return 0;
        var last = _chips[^1];
        if (point.Y > GetTop(last) + last.Height + 8) return _peers.Count;
        var bestDistance = double.MaxValue;
        var bestIndex = _insertIndex;
        var bestMidY = double.MaxValue;
        for (var i = 0; i < _chips.Count && i < _items.Count; i++)
        {
            var target = _items[i].Kind switch
            {
                QuickAddChipKind.NewWord => _insertIndex,
                QuickAddChipKind.Peer => _items[i].PeerIndex,
                QuickAddChipKind.MoveToEnd => _peers.Count,
                _ => -1
            };
            if (target < 0) continue;
            var chip = _chips[i];
            var left = GetLeft(chip);
            var top = GetTop(chip);
            var dx = Math.Max(0, Math.Max(left - point.X, point.X - (left + chip.Width)));
            var dy = Math.Max(0, Math.Max(top - point.Y, point.Y - (top + chip.Height)));
            var distance = Math.Sqrt(dx * dx + dy * dy);
            var midY = top + chip.Height / 2;
            if (distance < bestDistance - 0.5 || (Math.Abs(distance - bestDistance) <= 0.5 && midY < bestMidY))
            {
                bestDistance = distance;
                bestIndex = target;
                bestMidY = midY;
            }
        }
        return bestIndex;
    }

    private void FinishDrag(bool commit)
    {
        if (!_dragging) return;
        var chosen = _dragHoverIndex ?? _insertIndex;
        if (_overlay != null) Children.Remove(_overlay);
        if (_placeholder != null) Children.Remove(_placeholder);
        _overlay = null;
        _placeholder = null;
        _dragging = false;
        foreach (var chip in _chips) chip.Opacity = 1;
        if (commit)
        {
            _insertIndex = chosen;
            ChooseInsertIndex?.Invoke(chosen);
        }
        else
        {
            _insertIndex = _dragOriginIndex;
            PreviewInsertIndex?.Invoke(_dragOriginIndex);
            RebuildSlots();
        }
        _dragHoverIndex = null;
    }

    private int ChipIndexAt(Point point)
    {
        for (var i = 0; i < _chips.Count; i++)
        {
            var chip = _chips[i];
            var left = GetLeft(chip);
            var top = GetTop(chip);
            if (point.X >= left && point.X <= left + chip.Width && point.Y >= top && point.Y <= top + chip.Height)
                return i;
        }
        return -1;
    }

    private readonly record struct QuickAddChipItem(string Title, QuickAddChipKind Kind, int PeerIndex);
}

using System.Windows.Media;

namespace MeifengWubi.Ui;

// 造词窗用的珊瑚红主题色，与候选条「珊瑚红」高亮同一色
internal static class QuickAddTheme
{
    public static readonly Color Coral = Color.FromRgb(0xF5, 0x60, 0x60);
    public static readonly Brush CoralBrush = Frozen(Coral);
    public static readonly Brush CoralSoftBrush = Frozen(Color.FromArgb(0x1F, 0xF5, 0x60, 0x60));
    public static readonly Brush WhiteBrush = Frozen(Colors.White);

    private static Brush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}

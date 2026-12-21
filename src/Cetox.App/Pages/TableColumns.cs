using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Cetox.App.Pages;

/// <summary>
/// Review U-03: table columns that never run off the card. Text columns end in "…" with the whole text as a tooltip,
/// and the wide columns share what the window has left after the fixed ones (each keeps a smallest width).
/// </summary>
internal static class TableColumns
{
    /// <summary>A text cell that ends in "…" when it is too long, with the whole text as its tooltip.</summary>
    public static void Trim(GridViewColumn column, string path)
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new Binding(path));
        text.SetBinding(FrameworkElement.ToolTipProperty, new Binding(path) { Converter = NoEmptyTip.One });
        text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        column.DisplayMemberBinding = null;
        column.CellTemplate = new DataTemplate { VisualTree = text };
    }

    /// <summary>The given columns share the room the others leave, by their shares, never narrower than their smallest width.</summary>
    public static void Share(ListView list, params (GridViewColumn Column, double Share, double Min)[] wide)
    {
        void Fit()
        {
            if (list.View is not GridView view || list.ActualWidth <= 0) return;
            var others = view.Columns.Where(c => wide.All(w => w.Column != c)).Sum(c => double.IsNaN(c.Width) ? c.ActualWidth : c.Width);
            var room = list.ActualWidth - others - SystemParameters.VerticalScrollBarWidth - 14; // the row's own edges
            var shares = wide.Sum(w => w.Share);
            foreach (var (column, share, min) in wide) column.Width = Math.Max(min, room * share / shares);
        }
        list.SizeChanged += (_, _) => Fit();
        list.Loaded += (_, _) => Fit();
    }

    /// <summary>No tooltip for an empty cell (an empty tooltip box would pop up).</summary>
    private sealed class NoEmptyTip : IValueConverter
    {
        public static readonly NoEmptyTip One = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is string { Length: > 0 } s ? s : null;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}

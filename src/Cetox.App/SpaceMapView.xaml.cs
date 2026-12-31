using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Cetox.Core;
using Cetox.Core.Space;

namespace Cetox.App;

/// <summary>The map of the scanned folders (MAP-01, MAP-02). It shows one folder at a time; a click or Enter opens an area.</summary>
public partial class SpaceMapView : UserControl
{
    private SpaceNode? _root, _shown;

    public SpaceMapView()
    {
        InitializeComponent();
        var t = Texts.Current;
        Up.Content = t.MapUp;
        Hint.Text = t.MapHint;
        AutomationProperties.SetName(Group, t.FolderTreeHeading);
    }

    /// <summary>The user opened this folder, or went back up to it.</summary>
    public event Action<SpaceNode>? Opened;

    /// <summary>The folder the map shows now.</summary>
    public SpaceNode? Shown => _shown;

    /// <summary>A new scan: the map starts at its folder. Null: nothing scanned yet.</summary>
    public void Show(SpaceNode? root)
    {
        _root = root;
        Go(root);
    }

    private void Go(SpaceNode? folder)
    {
        _shown = folder;
        Up.IsEnabled = folder is not null && folder != _root;
        PathText.Text = folder?.FullPath ?? "";
        PathText.ToolTip = folder?.FullPath;
        Draw();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var focused = (Keyboard.FocusedElement as Button)?.Tag as SpaceNode;
        var inside = Areas.IsKeyboardFocusWithin;
        Draw();
        if (inside) Focus(focused);
    }

    private void Draw()
    {
        var t = Texts.Current;
        Areas.Children.Clear();
        if (_shown is not { } folder) return;
        var tiles = SpaceMap.Layout(folder, Areas.ActualWidth, Areas.ActualHeight);
        foreach (var tile in tiles) Areas.Children.Add(Area(t, tile));
        if (tiles.Count == 0 && Areas.ActualWidth > 0)
            Areas.Children.Add(new TextBlock { Text = t.MapEmpty, Style = (Style)FindResource("BodyStyle") });
    }

    private Control Area(TextSet t, MapTile tile)
    {
        var name = new TextBlock { Text = SpaceMap.Label(t, tile), TextTrimming = TextTrimming.CharacterEllipsis };
        var words = new StackPanel { Children = { name } };
        if (tile.Height >= 48) words.Children.Add(new TextBlock { Text = SizeFormat.Bytes(tile.Size), TextTrimming = TextTrimming.CharacterEllipsis });
        // Too small for words: the hint and the spoken name still say everything.
        if (tile.Width < 44 || tile.Height < 24) words.Visibility = Visibility.Hidden;

        Control area;
        if (tile.CanOpen)
        {
            var button = new Button { Style = (Style)FindResource("MapFolderStyle"), Tag = tile.Node };
            button.Click += (_, _) => Open(tile.Node!);
            area = button;
        }
        else area = new Label { Style = (Style)FindResource("MapRestStyle"), Tag = tile.Node };
        ((ContentControl)area).Content = words;
        area.Width = tile.Width;
        area.Height = tile.Height;
        var spoken = SpaceMap.Spoken(t, tile);
        area.ToolTip = spoken;
        AutomationProperties.SetName(area, spoken);
        AutomationProperties.SetAutomationId(area, tile.Part switch { MapPart.OwnFiles => "MapFiles", MapPart.SmallFolders => "MapSmall", _ => "MapFolder" });
        Canvas.SetLeft(area, tile.X);
        Canvas.SetTop(area, tile.Y);
        return area;
    }

    private void Open(SpaceNode folder)
    {
        Go(folder);
        Opened?.Invoke(folder);
        Focus(null);
    }

    private void OnUp(object sender, RoutedEventArgs e) => GoUp();

    private void GoUp()
    {
        if (_shown is not { Parent: { } parent } from || from == _root) return;
        Go(parent);
        Opened?.Invoke(parent);
        Focus(from);
    }

    /// <summary>The keyboard goes to this folder's area, else to the biggest one, else to Up: never lost with the old areas.</summary>
    private void Focus(SpaceNode? folder)
    {
        void Now()
        {
            var areas = Areas.Children.OfType<Button>().ToList();
            var target = areas.Find(a => folder is not null && a.Tag == folder) ?? areas.FirstOrDefault() ?? (Up.IsEnabled ? Up : null);
            target?.Focus();
        }
        Dispatcher.BeginInvoke(Now, DispatcherPriority.Input); // after the new areas have their place
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Back) return;
        GoUp();
        e.Handled = true;
    }
}

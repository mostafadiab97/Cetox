using System.Collections.ObjectModel;
using System.Globalization;
using Cetox.Core;
using Cetox.Core.Space;

namespace Cetox.App.Pages;

/// <summary>A folder row in the tree. Children are created when the row is first opened, so a tree of 100,000
/// folders stays light.</summary>
public sealed class FolderItem : System.ComponentModel.INotifyPropertyChanged
{
    private static readonly FolderItem Placeholder = new();
    private readonly SpaceNode? _node;
    private bool _loaded;

    private FolderItem() { }

    /// <summary>Open in the tree. Set before the tree is shown (the top folder starts open); the tree writes it back.</summary>
    public bool IsExpanded { get; set; }

    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public bool IsSelected
    {
        get => _selected;
        set { _selected = value; PropertyChanged?.Invoke(this, new(nameof(IsSelected))); }
    }

    private bool _selected;

    public FolderItem(SpaceNode node)
    {
        _node = node;
        if (node.Children.Count > 0 || (node.OwnFilesSize > 0 && node.Parent is not null)) Children.Add(Placeholder);
    }

    private FolderItem(string label, long size, double share)
    {
        Label = label;
        SizeText = SizeFormat.Bytes(size);
        SharePercent = share * 100;
    }

    public ObservableCollection<FolderItem> Children { get; } = [];

    public string Label { get; private set; } = "";
    public string SizeText { get; private set; } = "";
    public double SharePercent { get; private set; }
    public SpaceNode? Node => _node;

    public string SpokenText => $"{Label}, {SizeText}, {SharePercent.ToString("0", CultureInfo.InvariantCulture)}%";

    public void Describe(TextSet t)
    {
        if (_node is null) return;
        var notes = new List<string>();
        if (_node.IsLink) notes.Add(t.LinkNotFollowed);
        else if (_node.Incomplete) notes.Add(t.NotComplete);
        Label = notes.Count == 0 ? _node.Name : $"{_node.Name}  ({string.Join(", ", notes)})";
        SizeText = SizeFormat.Bytes(_node.Size);
        SharePercent = _node.ShareOfParent * 100;
    }

    public void LoadChildren(TextSet t)
    {
        if (_loaded || _node is null) return;
        _loaded = true;
        Children.Clear();
        var items = _node.Children.Where(c => c.Size > 0 || !c.Incomplete) // a stopped scan did not reach these
            .Select(c => { var f = new FolderItem(c); f.Describe(t); return f; }).ToList();
        if (_node.OwnFilesSize > 0)
        {
            var own = new FolderItem(t.OwnFiles, _node.OwnFilesSize, _node.Size > 0 ? (double)_node.OwnFilesSize / _node.Size : 0);
            var index = items.FindIndex(i => i.Node!.Size < _node.OwnFilesSize);
            items.Insert(index < 0 ? items.Count : index, own);
        }
        foreach (var i in items) Children.Add(i);
    }
}

public sealed record FileRow(string Name, string Folder, string SizeText, string ModifiedText)
{
    /// <summary>Second line of a row: the folder it is in and when it changed.</summary>
    public string Detail => $"{Folder} · {ModifiedText}";

    public override string ToString() => $"{Name}, {SizeText}, {ModifiedText}"; // spoken by screen readers
}

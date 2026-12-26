using System.ComponentModel;
using System.Windows;
using Cetox.Core;
using Cetox.Core.Actions;

namespace Cetox.App.Pages;

/// <summary>
/// One line of the review list. Safe places' files are listed and all included. The user's own files (FR-15) each get a
/// tick box, none ticked: big old files, duplicates (the copy that stays is shown and can be changed, Q45 A) and the
/// files of folders left by uninstalled apps (a tick box on the folder ticks all its files, Q46 A).
/// </summary>
public sealed class ReviewRow : INotifyPropertyChanged
{
    private bool _ticked;
    private PlannedFile? _file;
    private bool _keeper;

    public ReviewRow(string text, PlannedFile? file = null, int? group = null, string? folder = null, bool folderHeader = false, bool keeper = false,
        bool removable = true, string? whyNot = null, FolderChoice? copied = null)
    {
        Copied = copied;
        Removable = removable;
        WhyNot = whyNot;
        Text = text;
        _file = file;
        Group = group;
        Folder = folder;
        IsFolderHeader = folderHeader;
        _keeper = keeper;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Text { get; private set; }

    /// <summary>What the row shows (review F-06, U-04): for a file, its name first and the folder shortened after it.
    /// <see cref="Text"/> (the full line) stays for the spoken name, the tooltip and "Save list as text".</summary>
    public string Shown
    {
        get => _shown ?? Text;
        init => _shown = value;
    }

    private readonly string? _shown;

    /// <summary>The shortened folder after the name (muted); nothing for rows that are not files.</summary>
    public string? Where { get; init; }

    /// <summary>The full path, shown as the tooltip of a file's row; nothing for other rows.</summary>
    public string? FullPath => _file?.Path;

    /// <summary>For a copy of a copied folder (inbox 49): the choice of its group. The row's file stands for the whole
    /// folder; a tick puts all its files in the plan (<see cref="Planned"/>).</summary>
    public FolderChoice? Copied { get; }

    /// <summary>What a tick on this row puts in the plan: the file, or every file of a copied folder's copy.</summary>
    public IReadOnlyList<PlannedFile> Planned => File is not { } f ? [] : Copied is { } c ? c.Offer(f.Path) : [f];
    public int? Group { get; }
    public string? Folder { get; }
    public bool IsFolderHeader { get; }

    /// <summary>The file this row offers (null for headings and the copy that stays).</summary>
    public PlannedFile? File => _keeper ? null : _file;

    public PlannedFile? Candidate => _file;

    public bool IsKeeper => _keeper;

    public bool Ticked
    {
        get => _ticked;
        set
        {
            if (_ticked == value) return;
            _ticked = value;
            Changed(nameof(Ticked));
        }
    }

    /// <summary>False for a copy the safety guard would never remove (for example one in OneDrive): it can stay, never go.</summary>
    public bool Removable { get; }

    /// <summary>Why this copy can never be removed (shown instead of a tick box), or null.</summary>
    public string? WhyNot { get; }

    public Visibility WhyNotVisibility => WhyNot is not null && !_keeper ? Visibility.Visible : Visibility.Collapsed;

    public bool Choosable => (Removable && File is not null && File.UserChose) || IsFolderHeader;
    public Visibility TickVisibility => Choosable ? Visibility.Visible : Visibility.Collapsed;
    public Visibility KeepVisibility => Group is not null && File is not null ? Visibility.Visible : Visibility.Collapsed;
    public Visibility StaysVisibility => _keeper ? Visibility.Visible : Visibility.Collapsed;
    public string TickName => Texts.Current.ReviewChoose(Text.Trim());
    public string KeepName => Texts.Current.KeepThisCopyName(_file?.Path ?? "");
    public string KeepLabel => Texts.Current.KeepThisCopy;
    public string StaysLabel => Texts.Current.CopyStays;

    /// <summary>For a duplicate: this copy now stays (or not); the file it offers keeps track of the copy that stays.</summary>
    public void SetKeeper(bool keeper, string keeperPath)
    {
        _keeper = keeper;
        if (_file is not null) _file = _file with { KeepCopy = keeper ? null : keeperPath };
        if (keeper) Ticked = false;
        foreach (var p in new[] { nameof(File), nameof(Choosable), nameof(TickVisibility), nameof(KeepVisibility), nameof(StaysVisibility), nameof(IsKeeper), nameof(WhyNotVisibility) })
            Changed(p);
    }

    private void Changed(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public override string ToString() => (_keeper ? Texts.Current.CopyStays + " " : "") + Text
        + (WhyNot is not null && !_keeper ? " (" + WhyNot + ")" : ""); // saved as text and spoken
}

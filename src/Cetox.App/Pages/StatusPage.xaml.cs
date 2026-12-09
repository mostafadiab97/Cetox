using System.Windows.Controls;
using Cetox.Core;

namespace Cetox.App.Pages;

public partial class StatusPage : UserControl
{
    public StatusPage()
    {
        InitializeComponent();
        var t = Texts.Current;
        Heading.Text = t.StatusHeading;
        Intro.Text = t.StatusIntro;
    }

    /// <summary>Reads the checks the first time the page opens (they take a moment).</summary>
    public void LoadOnce()
    {
    }
}

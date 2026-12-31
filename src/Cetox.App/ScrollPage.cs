using System.Windows.Automation.Peers;
using System.Windows.Controls.Primitives;

namespace Cetox.App;

/// <summary>The clear part of a scroll bar beside its thumb: a click moves one page. Not named to screen readers, which move
/// the bar itself; a part without a name or a size would only be noise.</summary>
public sealed class ScrollPage : RepeatButton
{
    protected override AutomationPeer? OnCreateAutomationPeer() => null;
}

using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace Arto.Cad;

/// <summary>A section of a side pane: an icon on the strip and a part of the pane that opens and closes.</summary>
internal sealed record PaneSection(string Icon, string Title, Expander Body);

/// <summary>
/// A side pane of the window: a strip with its sections' icons stacked on it, which is always there, and the sections,
/// which open over the drawing while the pointer is on the pane and collapse by themselves, so the drawing does not move.
/// The sections work as tabs: one is open at a time, and its icon is marked.
/// </summary>
internal sealed partial class AutoPane : UserControl
{
    public const double Strip = 32;
    private readonly FrameworkElement body;
    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer timer;
    private bool inside, held;

    /// <param name="left">On the left of the window, so the strip is the outer edge.</param>
    public AutoPane(FrameworkElement pane, IReadOnlyList<PaneSection> sections, bool left)
    {
        body = pane;
        // Clear of the tabs over and under the drawing.
        body.Margin = new(0, 28, 0, 28);
        body.Visibility = Visibility.Collapsed;

        var strip = new StackPanel { Spacing = 2, Padding = new(4), Width = Strip };
        foreach (var section in sections)
        {
            var button = new ToggleButton
            {
                Content = Icons.Get(section.Icon), Width = 24, Height = 24, MinWidth = 0, MinHeight = 0, Padding = new(0),
                IsChecked = section.Body.IsExpanded, BorderThickness = new(0)
            };
            AutomationProperties.SetName(button, section.Title);
            ToolTipService.SetToolTip(button, section.Title);
            // A press on the open tab leaves it open.
            button.Click += (_, _) => { button.IsChecked = true; Open(section); };
            section.Body.RegisterPropertyChangedCallback(Expander.IsExpandedProperty, (_, _) =>
            {
                button.IsChecked = section.Body.IsExpanded;
                if (!section.Body.IsExpanded) return;
                foreach (var other in sections)
                    if (other != section) other.Body.IsExpanded = false;
            });
            // A section that is hidden has no tab.
            section.Body.RegisterPropertyChangedCallback(VisibilityProperty, (_, _) => button.Visibility = section.Body.Visibility);
            strip.Children.Add(button);
        }
        var edge = (Border)Microsoft.UI.Xaml.Markup.XamlReader.Load($"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    Background="{"{ThemeResource EstiBackground}"}" BorderBrush="{"{ThemeResource EstiBorder}"}"
                    BorderThickness="{(left ? "0,0,1,0" : "1,0,0,0")}"
                    CornerRadius="{(left ? "7,0,0,7" : "0,7,7,0")}" />
            """);
        edge.Child = strip;

        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Stretch };
        foreach (var part in left ? new[] { edge, body } : [body, edge]) row.Children.Add(part);
        Content = row;
        HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right;

        timer = DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(400);
        timer.IsRepeating = false;
        timer.Tick += (_, _) => Collapse();
        PointerEntered += (_, _) => { inside = true; timer.Stop(); body.Visibility = Visibility.Visible; };
        PointerExited += (_, _) => { inside = false; timer.Start(); };
        LostFocus += (_, _) => { if (!inside) timer.Start(); };
    }

    /// <summary>Opens the pane at a section.</summary>
    public void Open(PaneSection section)
    {
        timer.Stop();
        Visibility = Visibility.Visible;
        body.Visibility = Visibility.Visible;
        section.Body.IsExpanded = true;
        // After the pane has been laid out, so that there is somewhere to scroll to.
        DispatcherQueue.TryEnqueue(() => section.Body.StartBringIntoView());
    }

    /// <summary>Opens at a section and stays open until released with null, wherever the pointer is.</summary>
    public void Hold(PaneSection? section)
    {
        if (section is not null)
        {
            held = true;
            Open(section);
        }
        else if (held)
        {
            held = false;
            if (!inside) timer.Start();
        }
    }

    private void Collapse()
    {
        if (inside || held || XamlRoot is null) return;
        // It waits while a list it opened is up, a size or name is being typed in it, or the keyboard is working in it.
        if (VisualTreeHelper.GetOpenPopupsForXamlRoot(XamlRoot).Count > 0 || InUse())
        {
            timer.Start();
            return;
        }
        body.Visibility = Visibility.Collapsed;
    }

    private bool InUse()
    {
        if (Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(XamlRoot) is not Control focused
            || focused is not TextBox && focused.FocusState != FocusState.Keyboard) return false;
        for (DependencyObject? at = focused; at is not null; at = VisualTreeHelper.GetParent(at))
            if (ReferenceEquals(at, this)) return true;
        return false;
    }
}

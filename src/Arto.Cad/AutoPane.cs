using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace Arto.Cad;

/// <summary>
/// A side pane that collapses by itself to a narrow strip. It opens over the drawing while the pointer is on it, so the
/// drawing does not move, and the pin keeps it open beside the drawing.
/// </summary>
internal sealed partial class AutoPane : UserControl
{
    public const double Strip = 32;
    private readonly FrameworkElement body;
    private readonly ToggleButton pin = new() { Width = 28, Height = 28, MinWidth = 0, Padding = new(0) };
    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer timer;
    private bool inside;

    /// <summary>Raised when the pin changes, for the window to make room or give it back.</summary>
    public event Action<bool>? Pinned;

    /// <param name="left">On the left of the window, so the strip is the outer edge.</param>
    public AutoPane(FrameworkElement pane, string name, string icon, bool left)
    {
        body = pane;
        body.Visibility = Visibility.Collapsed;
        pin.Content = Icons.Get("pin");
        AutomationProperties.SetName(pin, $"Keep {name} open");
        ToolTipService.SetToolTip(pin, $"Keep {name} open");
        pin.Click += (_, _) => Pin(pin.IsChecked == true);

        var strip = new StackPanel { Spacing = 12, Padding = new(2, 4, 2, 4), Width = Strip };
        strip.Children.Add(pin);
        strip.Children.Add(Icons.Get(icon));
        var edge = (Border)Microsoft.UI.Xaml.Markup.XamlReader.Load($"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    Background="{"{ThemeResource EstiBackground}"}" BorderBrush="{"{ThemeResource EstiBorder}"}"
                    BorderThickness="{(left ? "0,0,1,0" : "1,0,0,0")}" />
            """);
        edge.Child = strip;

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        // A horizontal panel does not give its children the full height unless it has it itself.
        row.VerticalAlignment = VerticalAlignment.Stretch;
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

    public void Pin(bool keep)
    {
        pin.IsChecked = keep;
        timer.Stop();
        body.Visibility = keep || inside ? Visibility.Visible : Visibility.Collapsed;
        Pinned?.Invoke(keep);
    }

    private void Collapse()
    {
        if (inside || pin.IsChecked == true || XamlRoot is null) return;
        // It waits while a list it opened is up, or a size or name is being typed in it.
        if (VisualTreeHelper.GetOpenPopupsForXamlRoot(XamlRoot).Count > 0 || Typing())
        {
            timer.Start();
            return;
        }
        body.Visibility = Visibility.Collapsed;
    }

    private bool Typing()
    {
        if (Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(XamlRoot) is not TextBox box) return false;
        for (DependencyObject? at = box; at is not null; at = VisualTreeHelper.GetParent(at))
            if (ReferenceEquals(at, this)) return true;
        return false;
    }
}

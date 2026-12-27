using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Arto.Cad;

/// <summary>What the windows of ARTO's apps share: the button at each end of the menu row that folds a side panel.</summary>
internal static class Shell
{
    public static Button PanelButton(bool left, Action run)
    {
        var name = left ? "Show or hide the left panel" : "Show or hide the right panel";
        var button = new Button
        {
            Content = Icons.Get(left ? "panel--left" : "panel--right"), BorderThickness = new(0), Padding = new(6, 4, 6, 4),
            MinWidth = 0, MinHeight = 0, VerticalAlignment = VerticalAlignment.Center, Margin = new(4, 0, 4, 0),
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent)
        };
        AutomationProperties.SetName(button, name);
        ToolTipService.SetToolTip(button, $"{name} ({(left ? "Ctrl+B" : "Ctrl+Alt+B")})");
        button.Click += (_, _) => run();
        return button;
    }

    /// <summary>The menu bar with the two buttons at its ends.</summary>
    public static Grid Top(MenuBar menu, Button left, Button right)
    {
        var top = new Grid();
        foreach (var width in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto })
            top.ColumnDefinitions.Add(new() { Width = width });
        Grid.SetColumn(menu, 1);
        Grid.SetColumn(right, 2);
        top.Children.Add(left);
        top.Children.Add(menu);
        top.Children.Add(right);
        return top;
    }
}

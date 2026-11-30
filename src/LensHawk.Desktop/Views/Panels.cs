using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using LensHawk.Models;
using LensHawk.Services;

namespace LensHawk.Views;

/// <summary>Building blocks shared by the Library and Develop workspaces: panes, collapsible sections, the filmstrip,
/// photo thumbnails, star ratings and the histogram.</summary>
public static class Panels
{
    /// <summary>A rounded workspace pane.</summary>
    public static Border Pane(UIElement child, Thickness? padding = null, string background = "Brush.Panel")
    {
        var b = new Border { Child = child, CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1), Padding = padding ?? new Thickness(0), ClipToBounds = true };
        b.SetResourceReference(Border.BackgroundProperty, background);
        b.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return b;
    }

    /// <summary>A section with a clickable header that folds its content away, like Lightroom's panels.</summary>
    public static Border Section(string glyph, string title, UIElement content, bool open = true, UIElement? right = null)
    {
        var body = new Border { Child = content, Padding = new Thickness(14, 2, 14, 14), Visibility = open ? Visibility.Visible : Visibility.Collapsed };
        var chevron = Ui.Icon(open ? Ic.ChevronDown : Ic.ChevronRight, 11, "Brush.TextMuted");
        var head = new DockPanel();
        head.Children.Add(chevron.Also(c => { DockPanel.SetDock(c, Dock.Right); c.Margin = new Thickness(8, 0, 0, 0); }));
        if (right != null) { DockPanel.SetDock(right, Dock.Right); head.Children.Add(right); }
        head.Children.Add(Ui.Icon(glyph, 14, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 9, 0); DockPanel.SetDock(i, Dock.Left); }));
        head.Children.Add(Ui.Text(title.ToUpperInvariant(), size: 11.5, weight: FontWeights.SemiBold, muted: true));
        var header = new Button { Style = Ui.S("BaseButton"), Content = head, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(14, 11, 12, 11), ToolTip = open ? "Click to fold away" : "Click to open" };
        System.Windows.Automation.AutomationProperties.SetName(header, title);
        header.Click += (_, _) =>
        {
            bool show = body.Visibility != Visibility.Visible;
            body.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            chevron.Text = show ? Ic.ChevronDown : Ic.ChevronRight;
        };
        var dock = new DockPanel();
        dock.Children.Add(header.Also(h => DockPanel.SetDock(h, Dock.Top)));
        dock.Children.Add(body);
        var section = new Border { Child = dock, BorderThickness = new Thickness(0, 0, 0, 1) };
        section.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return section;
    }

    /// <summary>A row in a left-panel list (Catalog, Folders, Collections): icon, name and a count.</summary>
    public static Button ListRow(string glyph, string name, string count, bool selected, Action click, string? dotHex = null, double indent = 0)
    {
        var row = new DockPanel();
        row.Children.Add(Ui.Text(count, muted: true, size: 12).Also(t => { DockPanel.SetDock(t, Dock.Right); t.Margin = new Thickness(8, 0, 0, 0); }));
        if (dotHex != null) row.Children.Add(Ui.Dot(dotHex, 8).Also(d => { DockPanel.SetDock(d, Dock.Left); d.Margin = new Thickness(0, 0, 10, 0); }));
        else row.Children.Add(Ui.Icon(glyph, 14, selected ? "Brush.Accent" : "Brush.TextMuted").Also(i => { DockPanel.SetDock(i, Dock.Left); i.Margin = new Thickness(0, 0, 10, 0); }));
        row.Children.Add(Ui.Text(name, size: 13, weight: selected ? FontWeights.SemiBold : FontWeights.Normal));
        var b = new Button { Style = Ui.S("BaseButton"), Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10 + indent, 6, 10, 6), Margin = new Thickness(-8, 0, -8, 1) };
        if (selected) b.SetResourceReference(Control.BackgroundProperty, "Brush.RowSelected");
        System.Windows.Automation.AutomationProperties.SetName(b, name);
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>The photo's picture filling a fixed box (letterboxed, like Lightroom's grid cells).</summary>
    public static Border Thumb(Photo p, double width, double height, double radius = 6, string background = "Brush.Monitor", Stretch stretch = Stretch.Uniform)
    {
        var img = new Image { Source = PhotoArt.Picture(p), Stretch = stretch };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        var box = new Border { Width = width, Height = height, CornerRadius = new CornerRadius(radius), ClipToBounds = true, Child = img };
        box.SetResourceReference(Border.BackgroundProperty, background);
        // Round the picture's corners too when it fills the box.
        if (stretch == Stretch.UniformToFill)
            box.Clip = new RectangleGeometry(new Rect(0, 0, width, height), radius, radius);
        return box;
    }

    /// <summary>Five clickable stars. Clicking the current rating again clears it, like Lightroom.</summary>
    public static StackPanel Stars(Photo p, double size = 17)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 1; i <= 5; i++)
        {
            int n = i;
            var star = Ui.Icon(Ic.Star, size, n <= p.Rating ? "Brush.Accent" : "Brush.Track", filled: n <= p.Rating);
            var b = new Button { Style = Ui.S("BaseButton"), Content = star, Padding = new Thickness(2), MinHeight = 0, ToolTip = $"{n} star{(n == 1 ? "" : "s")} (press {n})" };
            System.Windows.Automation.AutomationProperties.SetName(b, $"{n} stars");
            b.Click += (_, _) => Catalog.SetRating(p, p.Rating == n ? 0 : n);
            row.Children.Add(b);
        }
        return row;
    }

    /// <summary>Histogram box with the camera settings underneath.</summary>
    public static StackPanel Histogram(Photo p)
    {
        var sp = new StackPanel();
        var box = new Border { Height = 96, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(6, 8, 6, 2), ClipToBounds = true };
        box.SetResourceReference(Border.BackgroundProperty, "Brush.Monitor");
        box.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        box.Child = new Image { Source = PhotoArt.Histogram(p), Stretch = Stretch.Fill };
        sp.Children.Add(box);
        var exif = new Grid { Margin = new Thickness(2, 8, 2, 0) };
        string[] items = [$"ISO {p.Iso}", p.FocalLength, p.Aperture, $"{p.Shutter} sec"];
        for (int i = 0; i < items.Length; i++)
        {
            exif.ColumnDefinitions.Add(new ColumnDefinition());
            var t = Ui.Text(items[i], muted: true, size: 11.5).At(i);
            t.HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : i == items.Length - 1 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
            exif.Children.Add(t);
        }
        sp.Children.Add(exif);
        return sp;
    }

    /// <summary>
    /// The filmstrip along the bottom: every photo in the current view, the selected one outlined. Clicking picks a
    /// photo; the strip scrolls so the selected photo is visible.
    /// </summary>
    public static Border Filmstrip(IReadOnlyList<Photo> photos, Photo selected, Action<Photo> pick, out Dictionary<Photo, Border> frames)
    {
        var strip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 10, 10, 10) };
        var map = new Dictionary<Photo, Border>();
        foreach (var p in photos)
        {
            var frame = new Border { BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(7), Margin = new Thickness(0, 0, 6, 0), Cursor = Cursors.Hand, Padding = new Thickness(1) };
            frame.Child = Thumb(p, 108, 72, 5, stretch: Stretch.UniformToFill);
            frame.ToolTip = $"{p.Title}\n{p.FileName} · {p.Captured:MMM d, yyyy}{(p.Rating > 0 ? " · " + p.StarsText : "")}";
            var target = p;
            frame.MouseLeftButtonUp += (_, e) => { e.Handled = true; pick(target); };
            map[p] = frame;
            strip.Children.Add(frame);
        }
        frames = map;
        Highlight(map, selected);
        var scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = strip, Focusable = false };
        var holder = Pane(scroll, background: "Brush.Timeline");
        holder.Loaded += (_, _) => { if (map.TryGetValue(selected, out var f)) f.BringIntoView(); };
        return holder;
    }

    public static void Highlight(Dictionary<Photo, Border> frames, Photo selected)
    {
        foreach (var (p, f) in frames)
        {
            if (p == selected) f.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
            else f.BorderBrush = Brushes.Transparent;
            f.Opacity = p == selected ? 1 : 0.78;
        }
        if (frames.TryGetValue(selected, out var sel)) sel.BringIntoView();
    }

    /// <summary>A key/value grid (Metadata panel).</summary>
    public static Grid Fields(IEnumerable<(string Key, string Value)> rows)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        int r = 0;
        foreach (var (k, v) in rows)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.Children.Add(Ui.Text(k, muted: true, size: 12).Also(t => { t.Margin = new Thickness(0, 3, 8, 3); t.VerticalAlignment = VerticalAlignment.Top; }).At(0, r));
            grid.Children.Add(Ui.Wrap(v, size: 12.5).Also(t => t.Margin = new Thickness(0, 3, 0, 3)).At(1, r));
            r++;
        }
        return grid;
    }

    /// <summary>A soft drop shadow for the photo on the stage.</summary>
    public static DropShadowEffect PhotoShadow() => new() { BlurRadius = 30, ShadowDepth = 6, Opacity = 0.5, Color = Colors.Black };

    /// <summary>A segmented group of small buttons (Grid / Loupe / Compare…). <paramref name="active"/> is highlighted.</summary>
    public static Border Segmented(IEnumerable<(string Label, string Glyph, string Tip, Action Click)> items, int active)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        int i = 0;
        foreach (var (label, glyph, tip, click) in items)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(Ui.Icon(glyph, 13).Also(x => x.Margin = new Thickness(0, 0, label.Length > 0 ? 6 : 0, 0)));
            if (label.Length > 0) content.Children.Add(new TextBlock { Text = label, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button { Style = Ui.S("BaseButton"), Content = content, Padding = new Thickness(10, 5, 10, 5), MinHeight = 28, ToolTip = tip, Margin = new Thickness(2) };
            System.Windows.Automation.AutomationProperties.SetName(b, label.Length > 0 ? label : tip);
            if (i == active)
            {
                b.SetResourceReference(Control.BackgroundProperty, "Brush.Surface");
                b.SetResourceReference(Control.ForegroundProperty, "Brush.Text");
            }
            else b.SetResourceReference(Control.ForegroundProperty, "Brush.TextMuted");
            b.Click += (_, _) => click();
            row.Children.Add(b);
            i++;
        }
        var border = new Border { Child = row, CornerRadius = new CornerRadius(9), BorderThickness = new Thickness(1), Padding = new Thickness(1) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return border;
    }

    /// <summary>The bar across the top of Library and Develop.</summary>
    public static Border TopBar(UIElement left, UIElement? middle, UIElement right)
    {
        var dock = new DockPanel();
        DockPanel.SetDock(right, Dock.Right);
        dock.Children.Add(right);
        DockPanel.SetDock(left, Dock.Left);
        dock.Children.Add(left);
        if (middle != null) dock.Children.Add(middle.Also(m => { if (m is FrameworkElement fe) fe.HorizontalAlignment = HorizontalAlignment.Center; }));
        else dock.Children.Add(new Border());
        var bar = new Border { Child = dock, Padding = new Thickness(18, 10, 14, 10), BorderThickness = new Thickness(0, 0, 0, 1) };
        bar.SetResourceReference(Border.BackgroundProperty, "Brush.PanelHeader");
        bar.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return bar;
    }

    /// <summary>"Library" / "Develop" title with a muted subtitle.</summary>
    public static StackPanel Title(string glyph, string title, string subtitle)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(Ui.Icon(glyph, 18, "Brush.Accent").Also(i => i.Margin = new Thickness(0, 0, 10, 0)));
        var t = new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
        t.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
        t.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        sp.Children.Add(t);
        sp.Children.Add(Ui.Text(subtitle, muted: true, size: 13).Also(x => { x.Margin = new Thickness(12, 2, 0, 0); x.MaxWidth = 360; }));
        return sp;
    }

    /// <summary>Copies the current Library state into a short summary line for status bars.</summary>
    public static string CountText(int shown, int total) => shown == total ? $"{total} photos" : $"{shown} of {total} photos";

    public static void Soon(string what) => Toaster.Soon(what);
}

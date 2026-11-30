using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using LensHawk.Models;
using LensHawk.Services;

namespace LensHawk.Views;

/// <summary>Home: greeting with quick actions, recent imports, collections, what's in this preview, smart collections
/// and what's coming next.</summary>
public sealed class HomeView : UserControl
{
    public HomeView()
    {
        var root = new StackPanel();
        root.Children.Add(Hero());

        root.Children.Add(SectionHeader("Recent imports", "Open in Library", () => { Catalog.Source = Catalog.PreviousImport; Catalog.Filter = "All"; MainWindow.Instance?.GoTo("library", force: true); }));
        var recent = SampleLibrary.RecentImports.Take(6).ToList();
        var strip = new UniformGrid { Columns = recent.Count, Margin = new Thickness(0, 0, -12, 24) };
        foreach (var p in recent) strip.Children.Add(PhotoCard(p).Also(c => c.Margin = new Thickness(0, 0, 12, 0)));
        root.Children.Add(strip);

        root.Children.Add(SectionHeader("Collections", "All photographs", () => { Catalog.Source = Catalog.AllPhotographs; MainWindow.Instance?.GoTo("library", force: true); }));
        var colls = new UniformGrid { Columns = SampleLibrary.Collections.Count, Margin = new Thickness(0, 0, -14, 24) };
        foreach (var c in SampleLibrary.Collections) colls.Children.Add(CollectionCard(c).Also(x => x.Margin = new Thickness(0, 0, 14, 0)));
        root.Children.Add(colls);

        var mid = new Grid { Margin = new Thickness(0, 0, 0, 18) };
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(18) });
        mid.ColumnDefinitions.Add(new ColumnDefinition());
        mid.Children.Add(WorksCard().At(0));
        mid.Children.Add(SmartCard().At(2));
        mid.Children.Add(NextCard().At(4));
        root.Children.Add(mid);
        Content = root;
    }

    private static FrameworkElement Hero()
    {
        var hero = new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(30, 26, 30, 26), Margin = new Thickness(0, 0, 0, 26) };
        hero.SetResourceReference(Border.BackgroundProperty, "Brush.Hero");
        var dock = new DockPanel();

        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        actions.Children.Add(HeroAction(Ic.Import, "Import photos", () => MainWindow.Instance?.GoTo("import")));
        actions.Children.Add(HeroAction(Ic.Images, "Library", () => MainWindow.Instance?.GoTo("library")));
        actions.Children.Add(HeroAction(Ic.Sliders, "Develop", () => MainWindow.Instance?.GoTo("develop")));
        actions.Children.Add(HeroAction(Ic.Export, "Export", () => MainWindow.Instance?.GoTo("export")));
        DockPanel.SetDock(actions, Dock.Right);
        dock.Children.Add(actions);

        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        int hour = DateTime.Now.Hour;
        string greeting = hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
        var title = new TextBlock { Text = greeting, FontSize = 30, FontWeight = FontWeights.Bold };
        title.SetResourceReference(TextBlock.FontFamilyProperty, "DisplayFont");
        title.SetResourceReference(TextBlock.ForegroundProperty, "Brush.HeroText");
        text.Children.Add(title);
        var all = SampleLibrary.Photos;
        text.Children.Add(Ui.Text($"{DateTime.Now:dddd, MMMM d}", size: 14, brushKey: "Brush.HeroMuted").Also(t => t.Margin = new Thickness(0, 6, 0, 0)));
        text.Children.Add(Ui.Text($"{all.Count} sample photos · {all.Count(p => p.Flag == PhotoFlag.Pick)} picks · {all.Count(p => p.Edited)} edited · {SampleLibrary.Collections.Count} collections", size: 13, brushKey: "Brush.HeroMuted").Also(t => t.Margin = new Thickness(0, 3, 0, 0)));
        dock.Children.Add(text);
        hero.Child = dock;
        return hero;
    }

    private static Button HeroAction(string glyph, string label, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Width = 112, Padding = new Thickness(8, 12, 8, 10), Margin = new Thickness(8, 0, 0, 0) };
        b.SetResourceReference(BackgroundProperty, "Brush.SidebarCard");
        var sp = new StackPanel();
        sp.Children.Add(Ui.Icon(glyph, 22, "Brush.Highlight").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center));
        sp.Children.Add(Ui.Wrap(label, size: 12.5).Also(t => { t.SetResourceReference(TextBlock.ForegroundProperty, "Brush.HeroText"); t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 7, 0, 0); }));
        b.Content = sp;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, label);
        return b;
    }

    private static DockPanel SectionHeader(string title, string? link, Action? onLink)
    {
        var dock = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        if (link != null)
        {
            var b = new Button { Style = Ui.S("LinkButton"), Content = link };
            b.Click += (_, _) => onLink?.Invoke();
            DockPanel.SetDock(b, Dock.Right);
            dock.Children.Add(b);
        }
        dock.Children.Add(new TextBlock { Text = title, Style = Ui.S("CardTitle"), VerticalAlignment = VerticalAlignment.Center });
        return dock;
    }

    /// <summary>A photo card (picture, title, date and stars) that opens the photo in Develop.</summary>
    private static Button PhotoCard(Photo p)
    {
        var sp = new StackPanel();
        var picture = new Border { Height = 118, CornerRadius = new CornerRadius(9), ClipToBounds = true };
        picture.Child = new Image { Source = PhotoArt.Picture(p), Stretch = Stretch.UniformToFill };
        picture.SizeChanged += (_, e) => picture.Clip = new RectangleGeometry(new Rect(e.NewSize), 9, 9);
        sp.Children.Add(picture);
        var row = new DockPanel { Margin = new Thickness(2, 9, 2, 0) };
        row.Children.Add(Ui.Text(p.StarsText, size: 11.5, brushKey: "Brush.Accent").Also(t => DockPanel.SetDock(t, Dock.Right)));
        row.Children.Add(Ui.Text(p.Title, size: 13.5, weight: FontWeights.SemiBold));
        sp.Children.Add(row);
        sp.Children.Add(Ui.Text($"{p.Captured:MMM d, yyyy} · {p.Extension}", muted: true, size: 12).Also(t => t.Margin = new Thickness(2, 2, 0, 0)));
        var button = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(10), Child = sp }, ToolTip = $"Open {p.Title} in Develop" };
        System.Windows.Automation.AutomationProperties.SetName(button, p.Title);
        button.Click += (_, _) => MainWindow.Instance?.OpenPhoto(p);
        return button;
    }

    /// <summary>A collection card with a three-photo mosaic.</summary>
    public static Button CollectionCard(PhotoCollection c)
    {
        var photos = c.Photos.OrderByDescending(p => p.Rating).Take(3).ToList();
        var mosaic = new Grid { Height = 132 };
        mosaic.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        mosaic.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3) });
        mosaic.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        mosaic.RowDefinitions.Add(new RowDefinition());
        mosaic.RowDefinitions.Add(new RowDefinition { Height = new GridLength(3) });
        mosaic.RowDefinitions.Add(new RowDefinition());
        for (int i = 0; i < photos.Count; i++)
        {
            var img = new Image { Source = PhotoArt.Picture(photos[i]), Stretch = Stretch.UniformToFill };
            var cell = new Border { ClipToBounds = true, Child = img };
            if (i == 0) { Grid.SetRowSpan(cell, 3); mosaic.Children.Add(cell.At(0, 0)); }
            else mosaic.Children.Add(cell.At(2, i == 1 ? 0 : 2));
        }
        var pictureBox = new Border { CornerRadius = new CornerRadius(9), ClipToBounds = true, Child = mosaic };
        pictureBox.SizeChanged += (_, e) => pictureBox.Clip = new RectangleGeometry(new Rect(e.NewSize), 9, 9);

        var sp = new StackPanel();
        sp.Children.Add(pictureBox);
        var row = new DockPanel { Margin = new Thickness(2, 10, 2, 0) };
        row.Children.Add(Ui.Text($"{c.Count} photos", muted: true, size: 12).Also(t => DockPanel.SetDock(t, Dock.Right)));
        row.Children.Add(Ui.Dot(c.Color, 9).Also(d => { d.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(d, Dock.Left); }));
        row.Children.Add(Ui.Text(c.Name, size: 14, weight: FontWeights.SemiBold));
        sp.Children.Add(row);
        sp.Children.Add(Ui.Text(c.Description, muted: true, size: 12).Also(t => t.Margin = new Thickness(2, 3, 0, 0)));
        var button = new Button { Style = Ui.S("CardButton"), Content = new Border { Style = Ui.S("Card"), Padding = new Thickness(10), Child = sp }, ToolTip = $"Show {c.Name} in the Library" };
        System.Windows.Automation.AutomationProperties.SetName(button, c.Name);
        button.Click += (_, _) => MainWindow.Instance?.ShowCollection(c.Name);
        return button;
    }

    private static Button Row(string glyph, string title, string subtitle, string right, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(-10, 0, -10, 0) };
        var row = new DockPanel();
        row.Children.Add(Ui.Icon(glyph, 16, "Brush.Accent").Also(i => { i.Margin = new Thickness(0, 0, 11, 0); DockPanel.SetDock(i, Dock.Left); }));
        row.Children.Add(Ui.Text(right, muted: true, size: 12).Also(x => { x.Margin = new Thickness(10, 0, 0, 0); DockPanel.SetDock(x, Dock.Right); }));
        var texts = new StackPanel();
        texts.Children.Add(Ui.Text(title, size: 13.5));
        texts.Children.Add(Ui.Text(subtitle, muted: true, size: 11.5));
        row.Children.Add(texts);
        b.Content = row;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, title);
        return b;
    }

    private static FrameworkElement WorksCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Check, "In this preview", "SHELL"));
        sp.Children.Add(Row(Ic.Images, "Library", "Grid, filmstrip, folders and collections", "G", () => MainWindow.Instance?.GoTo("library")));
        sp.Children.Add(Row(Ic.Star, "Rate, flag and label", "Stars, picks, rejects and color labels", "0–9", () => MainWindow.Instance?.GoTo("library")));
        sp.Children.Add(Row(Ic.Sliders, "Develop", $"{DevelopPanels.All.Count} panels, {DevelopPanels.SliderCount} sliders", "D", () => MainWindow.Instance?.GoTo("develop")));
        sp.Children.Add(Row(Ic.Histogram, "Histogram and metadata", "Camera, lens, exposure and keywords", "", () => MainWindow.Instance?.GoTo("library")));
        sp.Children.Add(Row(Ic.Contrast, "Light and dark mode", "Or match Windows in Settings", "", () => App.SetThemePreference(App.IsDark ? AppTheme.Light : AppTheme.Dark)));
        return Ui.Card(sp);
    }

    private static FrameworkElement SmartCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Sparkle, "Smart collections", null, new Button { Style = Ui.S("LinkButton"), Content = "New", Tag = "Creating smart collections" }
            .Also(b => b.Click += (o, _) => Toaster.Soon(o))));
        foreach (var c in SampleLibrary.SmartCollections)
        {
            var name = c.Name;
            sp.Children.Add(Row(c.Glyph, c.Name, c.Description, c.Count.ToString(), () => MainWindow.Instance?.ShowCollection(name)));
        }
        return Ui.Card(sp);
    }

    private static FrameworkElement NextCard()
    {
        var sp = new StackPanel();
        sp.Children.Add(Ui.CardHeader(Ic.Sparkle, "Coming to LensHawk"));
        foreach (var m in ModuleCatalog.Sidebar.Where(m => m.IsComingSoon).Take(5))
        {
            var key = m.Key;
            sp.Children.Add(Row(m.Glyph, m.Title, m.Tagline, "", () => MainWindow.Instance?.GoTo(key)));
        }
        return Ui.Card(sp);
    }
}

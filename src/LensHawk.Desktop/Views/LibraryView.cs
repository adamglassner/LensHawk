using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using LensHawk.Models;
using LensHawk.Services;

namespace LensHawk.Views;

/// <summary>
/// The Library module, laid out like Lightroom Classic's: Catalog, Folders, Collections and Publish Services on the
/// left; the photo grid with filters, sort and thumbnail size in the middle; the filmstrip underneath; and Histogram,
/// Rating &amp; Labels, Quick Develop, Keywords and Metadata on the right. Rating, flagging and labelling work on the
/// sample photos (in memory); importing, keywording, Quick Develop and publishing are coming soon.
/// </summary>
public sealed class LibraryView : UserControl, IKeyPage
{
    private readonly WrapPanel _grid = new() { Margin = new Thickness(14, 14, 0, 14) };
    private readonly StackPanel _left = new();
    private readonly StackPanel _right = new();
    private readonly Grid _filmHost = new();
    private readonly TextBlock _subtitle = new();
    private readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Dictionary<Photo, Border> _cells = [];
    private Dictionary<Photo, Border> _frames = [];
    private readonly Dictionary<string, RadioButton> _filterButtons = [];
    private readonly ScrollViewer _gridScroll;

    /// <summary>For the self-test: how many photos the grid is showing.</summary>
    public int CellsShown => _cells.Count;
    public IReadOnlyList<Photo> Shown { get; private set; } = [];

    public LibraryView()
    {
        Focusable = true;
        var root = new DockPanel();
        root.SetResourceReference(BackgroundProperty, "Brush.Workspace");
        root.Children.Add(Toolbar().Also(t => DockPanel.SetDock(t, Dock.Top)));
        root.Children.Add(StatusBar().Also(t => DockPanel.SetDock(t, Dock.Bottom)));

        var main = new Grid { Margin = new Thickness(8) };
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(252) });
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 320 });
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(292) });

        main.Children.Add(Panels.Pane(new ScrollViewer { Content = _left, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }).At(0));

        var center = new Grid();
        center.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        center.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        center.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _gridScroll = new ScrollViewer { Content = _grid, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false };
        center.Children.Add(Panels.Pane(_gridScroll, background: "Brush.Canvas").At(0, 0));
        center.Children.Add(_filmHost.At(0, 2));
        main.Children.Add(center.At(2));

        main.Children.Add(Panels.Pane(new ScrollViewer { Content = _right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }).At(4));
        root.Children.Add(main);
        Content = root;

        // Follow selection and rating changes only while the page is on screen.
        Loaded += (_, _) =>
        {
            Unsubscribe();
            Catalog.SelectionChanged += OnSelectionChanged;
            Catalog.PhotoChanged += OnPhotoChanged;
            Focus();
        };
        Unloaded += (_, _) => Unsubscribe();

        Rebuild();
    }

    private void Unsubscribe()
    {
        Catalog.SelectionChanged -= OnSelectionChanged;
        Catalog.PhotoChanged -= OnPhotoChanged;
    }

    // ===== Top bar =====

    private FrameworkElement Toolbar()
    {
        _subtitle.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        var left = Panels.Title(Ic.Images, "Library", "");
        left.Children.RemoveAt(2);
        _subtitle.FontSize = 13;
        _subtitle.Margin = new Thickness(12, 2, 0, 0);
        _subtitle.VerticalAlignment = VerticalAlignment.Center;
        left.Children.Add(_subtitle);

        var filters = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var f in Catalog.Filters)
        {
            var rb = new RadioButton { Style = Ui.S("ChipRadio"), Content = f, GroupName = "LibraryFilter", IsChecked = f == Catalog.Filter, Margin = new Thickness(0, 0, 6, 0), ToolTip = $"Show {f.ToLowerInvariant()} photos" };
            var name = f;
            rb.Checked += (_, _) => { if (Catalog.Filter != name) SetFilter(name); };
            _filterButtons[f] = rb;
            filters.Children.Add(rb);
        }

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(Panels.Segmented(
        [
            ("", Ic.Grid, "Grid (G)", () => { }),
            ("", Ic.Image, "Loupe (E)", () => MainWindow.Instance?.GoTo("develop")),
            ("", Ic.Panel, "Compare (C)", () => Toaster.Soon("Compare view")),
            ("", Ic.Apps, "Survey (N)", () => Toaster.Soon("Survey view")),
        ], 0).Also(s => s.Margin = new Thickness(0, 0, 10, 0)));

        var sort = new ComboBox { Width = 140, ItemsSource = Catalog.Sorts, SelectedItem = Catalog.Sort, ToolTip = "Sort order", VerticalAlignment = VerticalAlignment.Center };
        System.Windows.Automation.AutomationProperties.SetName(sort, "Sort");
        sort.SelectionChanged += (_, _) => { if (sort.SelectedItem is string s && s != Catalog.Sort) { Catalog.Sort = s; Rebuild(); } };
        right.Children.Add(sort);

        right.Children.Add(Ui.Icon(Ic.ZoomOut, 14, "Brush.TextMuted").Also(i => i.Margin = new Thickness(14, 0, 6, 0)));
        var size = new Slider { Minimum = 120, Maximum = 300, Value = Catalog.ThumbSize, Width = 110, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Thumbnail size" };
        System.Windows.Automation.AutomationProperties.SetName(size, "Thumbnail size");
        size.ValueChanged += (_, e) => { Catalog.ThumbSize = e.NewValue; BuildGrid(); };
        right.Children.Add(size);
        right.Children.Add(Ui.Icon(Ic.ZoomIn, 14, "Brush.TextMuted").Also(i => i.Margin = new Thickness(6, 0, 14, 0)));

        right.Children.Add(Ui.SoonButton("Importing photos", Ic.Import, "Import", "PrimaryButton", "Import photos (Ctrl+Shift+I)"));
        return Panels.TopBar(left, filters, right);
    }

    private FrameworkElement StatusBar()
    {
        var bar = new DockPanel();
        var hint = Ui.Text("Arrows move · 0–5 rate · P pick · X reject · U unflag · 6–9 labels · Enter or D opens Develop", muted: true, size: 12);
        DockPanel.SetDock(hint, Dock.Right);
        bar.Children.Add(hint);
        _status.FontSize = 12;
        _status.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        bar.Children.Add(_status);
        var border = new Border { Child = bar, Padding = new Thickness(18, 6, 18, 7), BorderThickness = new Thickness(0, 1, 0, 0) };
        border.SetResourceReference(Border.BackgroundProperty, "Brush.PanelHeader");
        border.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        return border;
    }

    // ===== Building =====

    private void Rebuild()
    {
        Shown = Catalog.Shown;
        if (Shown.Count > 0 && !Shown.Contains(Catalog.Selected)) Catalog.Selected = Shown[0];
        BuildLeft();
        BuildGrid();
        BuildFilmstrip();
        BuildRight();
        UpdateTexts();
    }

    private void UpdateTexts()
    {
        _subtitle.Text = $"{Catalog.SourceTitle} · {Panels.CountText(Shown.Count, Catalog.SourcePhotos.Count())}";
        var p = Catalog.Selected;
        _status.Text = $"{Catalog.SourceTitle}  ·  {Shown.Count} shown  ·  selected: {p.FileName} ({p.Title})";
    }

    private void BuildLeft()
    {
        _left.Children.Clear();
        var catalog = new StackPanel();
        catalog.Children.Add(Panels.ListRow(Ic.Images, Catalog.AllPhotographs, SampleLibrary.Photos.Count.ToString(), Catalog.Source == Catalog.AllPhotographs, () => SetSource(Catalog.AllPhotographs)));
        catalog.Children.Add(Panels.ListRow(Ic.Clock, Catalog.PreviousImport, "8", Catalog.Source == Catalog.PreviousImport, () => SetSource(Catalog.PreviousImport)));
        catalog.Children.Add(Panels.ListRow(Ic.Add, "Quick Collection", "0", false, () => Toaster.Soon("The Quick Collection (B)")));
        _left.Children.Add(Panels.Section(Ic.Document, "Catalog", catalog));

        var folders = new StackPanel();
        folders.Children.Add(Panels.ListRow(Ic.Folder, "Pictures", SampleLibrary.Photos.Count.ToString(), false, () => SetSource(Catalog.AllPhotographs)));
        foreach (var year in SampleLibrary.Folders.GroupBy(f => f.Path.Split('/')[1]))
        {
            folders.Children.Add(Panels.ListRow(Ic.Folder, year.Key, year.Sum(f => f.Count).ToString(), false, () => Toaster.Soon("Browsing by year"), indent: 12));
            foreach (var (path, count) in year)
            {
                string key = Catalog.FolderPrefix + path;
                folders.Children.Add(Panels.ListRow(Ic.FolderOpen, path.Split('/').Last(), count.ToString(), Catalog.Source == key, () => SetSource(key), indent: 24));
            }
        }
        var addFolder = Ui.ToolButton("Adding folders", Ic.Add, "Add a folder");
        _left.Children.Add(Panels.Section(Ic.Folder, "Folders", folders, right: addFolder));

        var collections = new StackPanel();
        foreach (var c in SampleLibrary.Collections)
            collections.Children.Add(Panels.ListRow(c.Glyph, c.Name, c.Count.ToString(), Catalog.Source == c.Name, () => SetSource(c.Name), dotHex: c.Color));
        collections.Children.Add(Ui.Text("SMART COLLECTIONS", muted: true, size: 10.5, weight: FontWeights.SemiBold).Also(t => t.Margin = new Thickness(2, 10, 0, 4)));
        foreach (var c in SampleLibrary.SmartCollections)
            collections.Children.Add(Panels.ListRow(c.Glyph, c.Name, c.Count.ToString(), Catalog.Source == c.Name, () => SetSource(c.Name)));
        var addCollection = Ui.ToolButton("Creating collections", Ic.Add, "New collection (Ctrl+N)");
        _left.Children.Add(Panels.Section(Ic.Stack, "Collections", collections, right: addCollection));

        var publish = new StackPanel();
        publish.Children.Add(Panels.ListRow(Ic.Folder, "Hard drive", "", false, () => Toaster.Soon("Publish services")));
        publish.Children.Add(Panels.ListRow(Ic.Web, "ShoreDrop (FTP)", "", false, () => Toaster.Soon("Publishing with ShoreDrop")));
        publish.Children.Add(Panels.ListRow(Ic.Tv, "CastHawk server", "", false, () => Toaster.Soon("Publishing to CastHawk")));
        _left.Children.Add(Panels.Section(Ic.Share, "Publish Services", publish, open: false));
    }

    private void BuildGrid()
    {
        _grid.Children.Clear();
        _cells.Clear();
        if (Shown.Count == 0)
        {
            var empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 80, 0, 0) };
            empty.Children.Add(Ui.Icon(Ic.Filter, 30, "Brush.Accent").Also(i => i.HorizontalAlignment = HorizontalAlignment.Center));
            empty.Children.Add(Ui.Text("No photos match", size: 16, weight: FontWeights.SemiBold).Also(t => { t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 10, 0, 4); }));
            empty.Children.Add(Ui.Text($"Nothing in {Catalog.SourceTitle} passes the “{Catalog.Filter}” filter.", muted: true).Also(t => t.HorizontalAlignment = HorizontalAlignment.Center));
            _grid.Children.Add(new Border { Width = 520, Child = empty });
            return;
        }
        int n = 1;
        foreach (var p in Shown) _grid.Children.Add(_cells[p] = Cell(p, n++));
        HighlightCells();
    }

    private Border Cell(Photo p, int index)
    {
        double w = Catalog.ThumbSize, h = w * 2 / 3;
        var picture = new Grid();
        picture.Children.Add(Panels.Thumb(p, w, h));
        // Flag (top-left) and edited badge (top-right), like Lightroom's thumbnail badges
        if (p.Flag != PhotoFlag.None)
        {
            var flag = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(5, 3, 5, 3), Margin = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)) };
            flag.Child = Ui.Icon(p.Flag == PhotoFlag.Pick ? Ic.Flag : Ic.Dismiss, 11, filled: true).Also(i => i.Foreground = p.Flag == PhotoFlag.Pick ? Brushes.White : PhotoArt.Solid("#FF8A8A"));
            flag.ToolTip = p.Flag == PhotoFlag.Pick ? "Flagged as a pick" : "Rejected";
            picture.Children.Add(flag);
            if (p.Flag == PhotoFlag.Reject) picture.Opacity = 0.55;
        }
        if (p.Edited)
        {
            var badge = new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(5, 3, 5, 3), Margin = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)), ToolTip = "Has develop settings" };
            badge.Child = Ui.Icon(Ic.Sliders, 11).Also(i => i.Foreground = Brushes.White);
            picture.Children.Add(badge);
        }
        var number = new TextBlock { Text = index.ToString(), FontSize = 10.5, Margin = new Thickness(7, 0, 0, 5), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Foreground = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)) };
        picture.Children.Add(number);

        var info = new DockPanel { Margin = new Thickness(2, 7, 2, 0), Width = w };
        var stars = Ui.Text(p.StarsText, size: 11.5, brushKey: "Brush.Accent");
        DockPanel.SetDock(stars, Dock.Right);
        info.Children.Add(stars);
        if (Labels.HexFor(p.Label) is string hex)
            info.Children.Add(Ui.Dot(hex, 8).Also(d => { d.Margin = new Thickness(0, 0, 6, 0); DockPanel.SetDock(d, Dock.Left); }));
        info.Children.Add(Ui.Text(p.FileName, muted: true, size: 11.5));

        var sp = new StackPanel();
        sp.Children.Add(picture);
        sp.Children.Add(info);
        var cell = new Border { Child = sp, Padding = new Thickness(8), Margin = new Thickness(0, 0, 12, 12), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(2), Cursor = Cursors.Hand };
        cell.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
        cell.ToolTip = $"{p.Title}\n{p.Captured:MMMM d, yyyy h:mm tt}\n{p.Camera} · {p.ExposureText}";
        System.Windows.Automation.AutomationProperties.SetName(cell, p.Title);
        cell.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            Focus();
            Catalog.Selected = p;
            if (e.ClickCount == 2) MainWindow.Instance?.GoTo("develop");
        };
        cell.MouseRightButtonUp += (_, e) => { e.Handled = true; Catalog.Selected = p; ContextMenuFor(p, cell); };
        return cell;
    }

    private void ContextMenuFor(Photo p, FrameworkElement target)
    {
        var menu = new ContextMenu { PlacementTarget = target };
        void Add(string header, Action action)
        {
            var item = new MenuItem { Header = header };
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
        Add("Open in Develop   D", () => MainWindow.Instance?.GoTo("develop"));
        Add("Edit in PixelHawk…", () => Toaster.Soon("Editing in PixelHawk"));
        menu.Items.Add(new Separator());
        Add("Flag as pick   P", () => Catalog.SetFlag(p, PhotoFlag.Pick));
        Add("Reject   X", () => Catalog.SetFlag(p, PhotoFlag.Reject));
        Add("Remove flag   U", () => Catalog.SetFlag(p, PhotoFlag.None));
        menu.Items.Add(new Separator());
        Add("Add to collection…", () => Toaster.Soon("Adding to collections"));
        Add("Show in Explorer", () => Toaster.Soon("Showing files in Explorer"));
        Add("Export…   Ctrl+Shift+E", () => Toaster.Soon("Exporting"));
        menu.IsOpen = true;
    }

    private void HighlightCells()
    {
        foreach (var (p, cell) in _cells)
        {
            if (p == Catalog.Selected)
            {
                cell.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
                cell.SetResourceReference(Border.BackgroundProperty, "Brush.RowSelected");
            }
            else
            {
                cell.BorderBrush = Brushes.Transparent;
                cell.SetResourceReference(Border.BackgroundProperty, "Brush.Panel");
            }
        }
        if (_cells.TryGetValue(Catalog.Selected, out var sel)) sel.BringIntoView();
    }

    private void BuildFilmstrip()
    {
        _filmHost.Children.Clear();
        _filmHost.Children.Add(Panels.Filmstrip(Shown, Catalog.Selected, p => Catalog.Selected = p, out _frames));
    }

    private void BuildRight()
    {
        _right.Children.Clear();
        var p = Catalog.Selected;
        _right.Children.Add(Panels.Section(Ic.Histogram, "Histogram", Panels.Histogram(p)));

        // Rating, flag and color label
        var rate = new StackPanel();
        var titleRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
        titleRow.Children.Add(Ui.Text(p.Title, size: 14, weight: FontWeights.SemiBold));
        rate.Children.Add(titleRow);
        rate.Children.Add(Row("Rating", Panels.Stars(p)));
        var flags = new StackPanel { Orientation = Orientation.Horizontal };
        flags.Children.Add(FlagButton(p, PhotoFlag.Pick, Ic.Flag, "Pick (P)"));
        flags.Children.Add(FlagButton(p, PhotoFlag.Reject, Ic.Dismiss, "Reject (X)"));
        flags.Children.Add(FlagButton(p, PhotoFlag.None, Ic.Erase, "Unflag (U)"));
        rate.Children.Add(Row("Flag", flags));
        var labels = new StackPanel { Orientation = Orientation.Horizontal };
        int key = 6;
        foreach (var l in Labels.All)
        {
            var swatch = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(5), Background = PhotoArt.Solid(l.Hex), BorderThickness = new Thickness(2) };
            swatch.SetResourceReference(Border.BorderBrushProperty, p.Label == l.Name ? "Brush.Text" : "Brush.Transparent");
            var b = new Button { Style = Ui.S("BaseButton"), Content = swatch, Padding = new Thickness(2), MinHeight = 0, Margin = new Thickness(0, 0, 3, 0), ToolTip = key <= 9 ? $"{l.Name} ({key})" : l.Name };
            System.Windows.Automation.AutomationProperties.SetName(b, l.Name + " label");
            var label = l.Name;
            b.Click += (_, _) => Catalog.SetLabel(p, label);
            labels.Children.Add(b);
            key++;
        }
        rate.Children.Add(Row("Label", labels));
        _right.Children.Add(Panels.Section(Ic.Star, "Rating & Labels", rate));

        // Quick Develop
        var qd = new StackPanel();
        qd.Children.Add(Row("Preset", new ComboBox { ItemsSource = new[] { "Default settings", "Hawk · Natural", "Hawk · Vivid landscape", "B&W · High contrast" }, SelectedIndex = 0, Width = 168 }
            .Also(c => c.SelectionChanged += (_, _) => { if (c.SelectedIndex > 0) { Toaster.Soon("Quick Develop presets"); c.SelectedIndex = 0; } })));
        foreach (var name in new[] { "Exposure", "Contrast", "Highlights", "Shadows", "Clarity", "Vibrance" })
        {
            var steps = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var s in new[] { "«", "‹", "›", "»" })
            {
                var b = new Button { Style = Ui.S("GhostButton"), Content = s, Width = 30, MinHeight = 24, Padding = new Thickness(0, 1, 0, 2), Margin = new Thickness(0, 0, 4, 0), Tag = "Quick Develop", ToolTip = $"{name} {(s is "«" or "‹" ? "down" : "up")}" };
                b.Click += (o, _) => Toaster.Soon(o);
                steps.Children.Add(b);
            }
            qd.Children.Add(Row(name, steps));
        }
        qd.Children.Add(Ui.SoonButton("Auto tone", Ic.Sparkle, "Auto tone", "GhostButton").Also(b => { b.HorizontalAlignment = HorizontalAlignment.Stretch; b.Margin = new Thickness(0, 8, 0, 0); }));
        _right.Children.Add(Panels.Section(Ic.Sliders, "Quick Develop", qd, open: false));

        // Keywords
        var kw = new WrapPanel();
        foreach (var k in p.Keywords.Append(p.Collection.ToLowerInvariant()).Append(p.Captured.Year.ToString()).Distinct())
            kw.Children.Add(Ui.Chip(k, Ic.Tag).Also(c => c.Margin = new Thickness(0, 0, 6, 6)));
        var addKw = new Button { Style = Ui.S("BaseButton"), Content = Ui.Chip("Add keyword", Ic.Add), Padding = new Thickness(0), Tag = "Keywording" };
        addKw.Click += (o, _) => Toaster.Soon(o);
        kw.Children.Add(addKw);
        _right.Children.Add(Panels.Section(Ic.Tag, "Keywords", kw));

        // Metadata
        _right.Children.Add(Panels.Section(Ic.Info, "Metadata", Panels.Fields(
        [
            ("File name", p.FileName),
            ("Folder", p.Folder),
            ("Captured", p.Captured.ToString("MMM d, yyyy h:mm tt")),
            ("Camera", p.Camera),
            ("Lens", p.Lens),
            ("Exposure", p.ExposureText),
            ("Focal length", p.FocalLength),
            ("Dimensions", $"{p.SizeText} ({p.MegapixelsText})"),
            ("File", $"{p.Extension} · {p.FileSizeText}"),
            ("Location", p.Location),
        ])));
    }

    private static DockPanel Row(string label, UIElement content)
    {
        var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
        row.Children.Add(Ui.Text(label, muted: true, size: 12.5).Also(t => { t.Width = 84; DockPanel.SetDock(t, Dock.Left); }));
        row.Children.Add(content);
        return row;
    }

    private static Button FlagButton(Photo p, PhotoFlag flag, string glyph, string tip)
    {
        bool on = p.Flag == flag && flag != PhotoFlag.None;
        var b = new Button { Style = Ui.S("GhostButton"), Content = Ui.Icon(glyph, 13, on ? "Brush.Accent" : null, filled: on), Padding = new Thickness(8, 4, 8, 4), MinHeight = 28, Margin = new Thickness(0, 0, 6, 0), ToolTip = tip };
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => Catalog.SetFlag(p, flag);
        return b;
    }

    // ===== Changes =====

    private void OnSelectionChanged()
    {
        HighlightCells();
        Panels.Highlight(_frames, Catalog.Selected);
        BuildRight();
        UpdateTexts();
    }

    private void OnPhotoChanged(Photo p)
    {
        // A rating, flag or label changed: redraw that cell (or everything, if the filter now hides it).
        var shown = Catalog.Shown;
        if (!shown.SequenceEqual(Shown)) { Rebuild(); return; }
        if (_cells.TryGetValue(p, out var old))
        {
            int i = _grid.Children.IndexOf(old);
            var fresh = Cell(p, i + 1);
            _grid.Children.RemoveAt(i);
            _grid.Children.Insert(i, fresh);
            _cells[p] = fresh;
            HighlightCells();
        }
        BuildLeft();
        if (p == Catalog.Selected) BuildRight();
    }

    public void SetFilter(string filter)
    {
        Catalog.Filter = filter;
        if (_filterButtons.TryGetValue(filter, out var rb) && rb.IsChecked != true) rb.IsChecked = true;
        Rebuild();
    }

    public void SetSource(string source)
    {
        Catalog.Source = source;
        Rebuild();
        _gridScroll.ScrollToTop();
        MainWindow.Instance?.RefreshCollections();
    }

    // ===== Keyboard (Lightroom's Library keys) =====

    public bool HandleKeyDown(KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.None || e.OriginalSource is TextBox or ComboBox) return false;
        var p = Catalog.Selected;
        int columns = Math.Max(1, (int)((_grid.ActualWidth - 14) / (Catalog.ThumbSize + 32)));
        switch (e.Key)
        {
            case Key.Right: Catalog.Selected = Catalog.Step(1); return true;
            case Key.Left: Catalog.Selected = Catalog.Step(-1); return true;
            case Key.Down: Catalog.Selected = Catalog.Step(columns); return true;
            case Key.Up: Catalog.Selected = Catalog.Step(-columns); return true;
            case Key.Home: if (Shown.Count > 0) Catalog.Selected = Shown[0]; return true;
            case Key.End: if (Shown.Count > 0) Catalog.Selected = Shown[^1]; return true;
            case Key.P: Catalog.SetFlag(p, PhotoFlag.Pick); return true;
            case Key.X: Catalog.SetFlag(p, PhotoFlag.Reject); return true;
            case Key.U: Catalog.SetFlag(p, PhotoFlag.None); return true;
            case Key.Enter: case Key.E: MainWindow.Instance?.GoTo("develop"); return true;
            case Key.C: Toaster.Soon("Compare view"); return true;
            case Key.N: Toaster.Soon("Survey view"); return true;
            case Key.B: Toaster.Soon("The Quick Collection (B)"); return true;
        }
        int digit = e.Key is >= Key.D0 and <= Key.D9 ? e.Key - Key.D0 : e.Key is >= Key.NumPad0 and <= Key.NumPad9 ? e.Key - Key.NumPad0 : -1;
        if (digit is >= 0 and <= 5) { Catalog.SetRating(p, digit); return true; }
        if (digit is >= 6 and <= 9) { Catalog.SetLabel(p, Labels.All[digit - 6].Name); return true; }
        return false;
    }
}

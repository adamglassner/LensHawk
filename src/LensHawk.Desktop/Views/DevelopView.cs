using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using LensHawk.Models;
using LensHawk.Services;

namespace LensHawk.Views;

/// <summary>
/// The Develop module, laid out like Lightroom Classic's: Navigator, Presets, Snapshots and History on the left; the
/// photo on a dark stage in the middle with the filmstrip underneath; and the Histogram, tool strip (crop, healing,
/// red eye, masking) and the adjustment panels (Basic, Tone Curve, Color Mixer, Color Grading, Detail, Lens
/// Corrections, Transform, Effects, Calibration) on the right. The sliders move and reset, but applying them to the
/// photo is coming soon, so the picture doesn't change yet.
/// </summary>
public sealed class DevelopView : UserControl, IKeyPage
{
    private readonly Grid _stage = new();
    private readonly StackPanel _left = new();
    private readonly StackPanel _adjustments = new();
    private readonly Border _histogramHost = new();
    private readonly Grid _filmHost = new();
    private readonly TextBlock _subtitle = new();
    private readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center };
    private Dictionary<Photo, Border> _frames = [];
    private readonly List<(Slider Slider, Adjustment Adjustment)> _sliders = [];

    public Photo Photo => Catalog.Selected;
    /// <summary>For the self-test: how many adjustment sliders are on the page.</summary>
    public int SlidersShown => _sliders.Count;
    /// <summary>How many sliders differ from their defaults.</summary>
    public int ChangedSliders => _sliders.Count(s => Math.Abs(s.Slider.Value - s.Adjustment.Default) > 1e-6);

    public DevelopView()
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
        main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(324) });

        main.Children.Add(Panels.Pane(new ScrollViewer { Content = _left, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false }).At(0));

        var center = new Grid();
        center.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        center.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) });
        center.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        center.Children.Add(Panels.Pane(_stage, background: "Brush.Monitor").At(0, 0));
        center.Children.Add(_filmHost.At(0, 2));
        main.Children.Add(center.At(2));

        main.Children.Add(RightPanel().At(4));
        root.Children.Add(main);
        Content = root;

        // Follow the selected photo only while the page is on screen.
        Loaded += (_, _) => { Catalog.SelectionChanged -= OnSelectionChanged; Catalog.SelectionChanged += OnSelectionChanged; Focus(); };
        Unloaded += (_, _) => Catalog.SelectionChanged -= OnSelectionChanged;

        _filmHost.Children.Add(Panels.Filmstrip(Catalog.Shown is { Count: > 0 } shown ? shown : SampleLibrary.Photos.ToList(), Photo, p => Catalog.Selected = p, out _frames));
        ShowPhoto();
    }

    // ===== Bars =====

    private FrameworkElement Toolbar()
    {
        var left = Panels.Title(Ic.Sliders, "Develop", "");
        left.Children.RemoveAt(2);
        _subtitle.FontSize = 13;
        _subtitle.Margin = new Thickness(12, 2, 0, 0);
        _subtitle.VerticalAlignment = VerticalAlignment.Center;
        _subtitle.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        left.Children.Add(_subtitle);

        var middle = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        middle.Children.Add(Panels.Segmented(
        [
            ("Loupe", Ic.Image, "Loupe view", () => { }),
            ("Before / After", Ic.Panel, "Before and after (Y)", () => Toaster.Soon("Before and after views")),
        ], 0).Also(s => s.Margin = new Thickness(0, 0, 10, 0)));
        middle.Children.Add(Panels.Segmented(
        [
            ("Fit", Ic.Fit, "Fit the photo to the window", () => { }),
            ("Fill", Ic.Maximize, "Fill the window", () => Toaster.Soon("Zooming")),
            ("1:1", Ic.ZoomIn, "100% (Z)", () => Toaster.Soon("Zooming")),
        ], 0));

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(NavButton(Ic.ChevronLeft, "Previous photo (←)", () => Catalog.Selected = Catalog.Step(-1)));
        right.Children.Add(NavButton(Ic.ChevronRight, "Next photo (→)", () => Catalog.Selected = Catalog.Step(1)));
        right.Children.Add(Ui.Separator());
        right.Children.Add(Ui.ToolButton("Undo", Ic.Undo, "Undo (Ctrl+Z)"));
        right.Children.Add(Ui.ToolButton("Redo", Ic.Redo, "Redo (Ctrl+Y)"));
        right.Children.Add(Ui.Separator());
        right.Children.Add(Ui.SoonButton("Editing in PixelHawk", Ic.ImageEdit, "Edit in PixelHawk", "GhostButton", "Open the photo in PixelHawk (Ctrl+E)").Also(b => b.Margin = new Thickness(0, 0, 8, 0)));
        right.Children.Add(Ui.SoonButton("Exporting", Ic.Export, "Export", "PrimaryButton", "Export the photo (Ctrl+Shift+E)"));
        return Panels.TopBar(left, middle, right);
    }

    private static Button NavButton(string glyph, string tip, Action click)
    {
        var b = new Button { Style = Ui.S("BaseButton"), Content = Ui.Icon(glyph, 14), Padding = new Thickness(8), MinHeight = 32, MinWidth = 32, ToolTip = tip };
        b.SetResourceReference(ForegroundProperty, "Brush.Text");
        System.Windows.Automation.AutomationProperties.SetName(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    private FrameworkElement StatusBar()
    {
        var bar = new DockPanel();
        var hint = Ui.Text("← → next photo · double-click a slider to reset it · \\ before/after · R crop · G Library", muted: true, size: 12);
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

    // ===== Right panel =====

    private FrameworkElement RightPanel()
    {
        var dock = new DockPanel();

        var bottom = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(12, 10, 12, 12) };
        var copy = Ui.SoonButton("Copying develop settings", Ic.Copy, "Copy…", "GhostButton", "Copy settings to other photos (Ctrl+Shift+C)").Also(b => { b.Width = 140; b.Margin = new Thickness(0, 0, 8, 0); });
        var reset = new Button { Style = Ui.S("GhostButton"), Width = 140, ToolTip = "Put every slider back to its default (Ctrl+Shift+R)" };
        var resetRow = new StackPanel { Orientation = Orientation.Horizontal };
        resetRow.Children.Add(Ui.Icon(Ic.Undo, 15).Also(i => i.Margin = new Thickness(0, 0, 7, 0)));
        resetRow.Children.Add(new TextBlock { Text = "Reset", VerticalAlignment = VerticalAlignment.Center });
        reset.Content = resetRow;
        System.Windows.Automation.AutomationProperties.SetName(reset, "Reset");
        reset.Click += (_, _) => ResetAll();
        bottom.Children.Add(copy);
        bottom.Children.Add(reset);
        var bottomBorder = new Border { Child = bottom, BorderThickness = new Thickness(0, 1, 0, 0) };
        bottomBorder.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        DockPanel.SetDock(bottomBorder, Dock.Bottom);
        dock.Children.Add(bottomBorder);

        var top = new StackPanel();
        top.Children.Add(Panels.Section(Ic.Histogram, "Histogram", _histogramHost));

        // Tool strip under the histogram, like Lightroom's
        var tools = new UniformGrid { Rows = 1, Margin = new Thickness(12, 10, 12, 10) };
        foreach (var (glyph, name, tip) in new[]
        {
            (Ic.Crop, "Crop & straighten", "Crop overlay (R)"),
            (Ic.Heal, "The healing brush", "Healing (Q)"),
            (Ic.Eye, "Red-eye correction", "Red eye correction"),
            (Ic.Mask, "Masking", "Masking (Shift+W)"),
            (Ic.Wand, "AI denoise", "Denoise and raw details"),
        })
        {
            var b = Ui.SoonButton(name, glyph, null, "GhostButton", tip);
            b.Margin = new Thickness(2, 0, 2, 0);
            b.Padding = new Thickness(0, 7, 0, 7);
            tools.Children.Add(b);
        }
        var toolBorder = new Border { Child = tools, BorderThickness = new Thickness(0, 0, 0, 1) };
        toolBorder.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        top.Children.Add(toolBorder);
        DockPanel.SetDock(top, Dock.Top);
        dock.Children.Add(top);

        dock.Children.Add(new ScrollViewer { Content = _adjustments, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false });
        return Panels.Pane(dock);
    }

    private void BuildAdjustments()
    {
        _adjustments.Children.Clear();
        _sliders.Clear();
        foreach (var panel in DevelopPanels.All)
        {
            var body = new StackPanel();
            if (panel.Special == "curve") body.Children.Add(ToneCurve());
            if (panel.Special == "lens")
            {
                body.Children.Add(new CheckBox { Content = "Remove chromatic aberration", IsChecked = Photo.IsRaw, Margin = new Thickness(0, 2, 0, 4), Tag = "Lens corrections" }.Also(c => c.Click += (o, _) => Toaster.Soon(o)));
                body.Children.Add(new CheckBox { Content = "Enable profile corrections", IsChecked = Photo.Edited, Margin = new Thickness(0, 2, 0, 4), Tag = "Lens profiles" }.Also(c => c.Click += (o, _) => Toaster.Soon(o)));
                body.Children.Add(Ui.Text($"Profile: {Photo.Lens}", muted: true, size: 12).Also(t => t.Margin = new Thickness(0, 2, 0, 4)));
            }
            if (panel.Key == "basic") body.Children.Add(ProfileRow());
            for (int i = 0; i < panel.Adjustments.Count; i++)
            {
                var a = panel.Adjustments[i];
                if (a.Group != null)
                    body.Children.Add(Ui.Text(a.Group.ToUpperInvariant(), muted: true, size: 10.5, weight: FontWeights.SemiBold).Also(t => t.Margin = new Thickness(0, 10, 0, 2)));
                body.Children.Add(SliderRow(a, DevelopPanels.ValueFor(Photo, panel, i)));
            }
            _adjustments.Children.Add(Panels.Section(panel.Glyph, panel.Title, body, open: panel.OpenByDefault));
        }
    }

    private FrameworkElement ProfileRow()
    {
        var row = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        var auto = Ui.SoonButton("Auto settings", Ic.Sparkle, "Auto", "GhostButton", "Auto settings (Ctrl+U)").Also(b => { b.Padding = new Thickness(10, 3, 10, 3); b.MinHeight = 26; });
        DockPanel.SetDock(auto, Dock.Right);
        row.Children.Add(auto);
        row.Children.Add(Ui.Text("Profile", muted: true, size: 12.5).Also(t => { t.Width = 64; DockPanel.SetDock(t, Dock.Left); }));
        var combo = new ComboBox { ItemsSource = new[] { Photo.IsRaw ? "Hawk Color" : "Embedded", "Hawk Vivid", "Hawk Landscape", "Hawk Monochrome" }, SelectedIndex = 0, Margin = new Thickness(0, 0, 8, 0) };
        combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex > 0) { Toaster.Soon("Camera profiles"); combo.SelectedIndex = 0; } };
        row.Children.Add(combo);
        return row;
    }

    private FrameworkElement SliderRow(Adjustment a, double value)
    {
        var grid = new Grid { Margin = new Thickness(0, 1, 0, 1) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(84) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
        var label = Ui.Text(a.Name, size: 12.5).Also(t => { t.Cursor = Cursors.Hand; t.ToolTip = $"Double-click to reset {a.Name}"; });
        var slider = new Slider { Minimum = a.Min, Maximum = a.Max, Value = value, SmallChange = a.Step, LargeChange = a.Step * 10, VerticalAlignment = VerticalAlignment.Center };
        if (a.Step < 1) { slider.TickFrequency = a.Step; slider.IsSnapToTickEnabled = true; }
        if (a.Gradient is { Length: > 1 } stops)
        {
            slider.Style = Ui.S("GradientSlider");
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            for (int i = 0; i < stops.Length; i++) brush.GradientStops.Add(new GradientStop(PhotoArt.ParseColor(stops[i]), i / (double)(stops.Length - 1)));
            brush.Freeze();
            slider.Background = brush;
        }
        System.Windows.Automation.AutomationProperties.SetName(slider, a.Name);
        var readout = new TextBlock { Text = a.Format(value), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI") };
        readout.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextMuted");
        slider.ValueChanged += (_, e) =>
        {
            double v = Math.Round(e.NewValue / a.Step) * a.Step;
            readout.Text = a.Format(v);
            bool changed = Math.Abs(v - a.Default) > 1e-6;
            readout.SetResourceReference(TextBlock.ForegroundProperty, changed ? "Brush.Accent" : "Brush.TextMuted");
        };
        if (Math.Abs(value - a.Default) > 1e-6) readout.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Accent");
        void Reset() => slider.Value = a.Default;
        label.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) { Reset(); e.Handled = true; } };
        slider.PreviewMouseDoubleClick += (_, e) => { Reset(); e.Handled = true; };
        grid.Children.Add(label.At(0));
        grid.Children.Add(slider.At(1));
        grid.Children.Add(readout.At(2));
        _sliders.Add((slider, a));
        return grid;
    }

    private static FrameworkElement ToneCurve()
    {
        const double S = 260;
        var canvas = new Canvas { Width = S, Height = 150, ClipToBounds = true };
        for (int i = 1; i < 4; i++)
        {
            var v = new Line { X1 = S * i / 4, X2 = S * i / 4, Y1 = 0, Y2 = 150, StrokeThickness = 1 };
            v.SetResourceReference(Shape.StrokeProperty, "Brush.GridLine");
            var h = new Line { X1 = 0, X2 = S, Y1 = 150.0 * i / 4, Y2 = 150.0 * i / 4, StrokeThickness = 1 };
            h.SetResourceReference(Shape.StrokeProperty, "Brush.GridLine");
            canvas.Children.Add(v);
            canvas.Children.Add(h);
        }
        var diagonal = new Line { X1 = 0, Y1 = 150, X2 = S, Y2 = 0, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 3, 3 } };
        diagonal.SetResourceReference(Shape.StrokeProperty, "Brush.TextMuted");
        canvas.Children.Add(diagonal);
        var curve = new Path { StrokeThickness = 2, Data = Geometry.Parse(FormattableString.Invariant($"M0,150 C{S * 0.3},{150 * 0.88} {S * 0.6},{150 * 0.25} {S},0")) };
        curve.SetResourceReference(Shape.StrokeProperty, "Brush.Text");
        canvas.Children.Add(curve);
        foreach (var (x, y) in new[] { (0.25, 0.8), (0.5, 0.47), (0.75, 0.18) })
        {
            var dot = new Ellipse { Width = 9, Height = 9, StrokeThickness = 2 };
            dot.SetResourceReference(Shape.FillProperty, "Brush.Surface");
            dot.SetResourceReference(Shape.StrokeProperty, "Brush.Accent");
            Canvas.SetLeft(dot, S * x - 4.5);
            Canvas.SetTop(dot, 150 * y - 4.5);
            canvas.Children.Add(dot);
        }
        var box = new Border { Child = canvas, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(6), Margin = new Thickness(0, 2, 0, 8), ToolTip = "Editing the curve is coming soon", HorizontalAlignment = HorizontalAlignment.Left };
        box.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceAlt");
        box.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        var sp = new StackPanel();
        sp.Children.Add(box);
        var channels = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        RadioButton? parametric = null;
        foreach (var c in new[] { "Parametric", "Point", "Red", "Green", "Blue" })
        {
            var rb = new RadioButton { Style = Ui.S("ChipRadio"), Content = c, GroupName = "CurveChannel", IsChecked = c == "Parametric", Margin = new Thickness(0, 0, 4, 4), FontSize = 11.5 };
            if (c == "Parametric") parametric = rb;
            else rb.Click += (_, _) => { Toaster.Soon("Point and channel curves"); if (parametric != null) parametric.IsChecked = true; };
            channels.Children.Add(rb);
        }
        sp.Children.Add(channels);
        return sp;
    }

    // ===== Left panel =====

    private void BuildLeft()
    {
        _left.Children.Clear();
        var p = Photo;
        var nav = new StackPanel();
        nav.Children.Add(Panels.Thumb(p, 222, 148, 8, stretch: Stretch.Uniform));
        nav.Children.Add(Ui.Text($"{p.Title} · {p.SizeText}", muted: true, size: 11.5).Also(t => t.Margin = new Thickness(0, 8, 0, 0)));
        _left.Children.Add(Panels.Section(Ic.Image, "Navigator", nav));

        var presets = new StackPanel();
        foreach (var (group, names) in DevelopPanels.Presets)
        {
            presets.Children.Add(Ui.Text(group.ToUpperInvariant(), muted: true, size: 10.5, weight: FontWeights.SemiBold).Also(t => t.Margin = new Thickness(2, 8, 0, 4)));
            foreach (var name in names)
            {
                var preview = Panels.ListRow(Ic.Filter, name, "", false, () => Toaster.Soon("Develop presets"));
                preview.ToolTip = $"{group} · {name}\nApplying presets is coming soon";
                presets.Children.Add(preview);
            }
        }
        var addPreset = Ui.ToolButton("Creating presets", Ic.Add, "Create a preset");
        _left.Children.Add(Panels.Section(Ic.Sparkle, "Presets", presets, right: addPreset));

        var snaps = new StackPanel();
        snaps.Children.Add(Ui.Text("No snapshots yet.", muted: true, size: 12.5).Also(t => t.Margin = new Thickness(2, 2, 0, 2)));
        var addSnap = Ui.ToolButton("Snapshots", Ic.Add, "Create a snapshot");
        _left.Children.Add(Panels.Section(Ic.Camera, "Snapshots", snaps, open: false, right: addSnap));

        var history = new StackPanel();
        bool first = true;
        foreach (var step in DevelopPanels.HistoryFor(p))
        {
            history.Children.Add(Panels.ListRow(Ic.History, step, "", first, () => Toaster.Soon("Going back in history")));
            first = false;
        }
        var clear = Ui.ToolButton("Clearing history", Ic.Delete, "Clear history");
        _left.Children.Add(Panels.Section(Ic.History, "History", history, right: clear));
    }

    // ===== Stage =====

    private void BuildStage()
    {
        _stage.Children.Clear();
        var p = Photo;
        var img = new Image { Source = PhotoArt.Picture(p), Stretch = Stretch.Uniform, Margin = new Thickness(36, 52, 36, 40), Effect = Panels.PhotoShadow() };
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        _stage.Children.Add(img);

        var pill = new Border { CornerRadius = new CornerRadius(14), Padding = new Thickness(12, 5, 12, 6), Margin = new Thickness(0, 12, 0, 0), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)) };
        var pillRow = new StackPanel { Orientation = Orientation.Horizontal };
        pillRow.Children.Add(Ui.Icon(Ic.Sparkle, 12).Also(i => { i.Foreground = PhotoArt.Solid("#FFD08A"); i.Margin = new Thickness(0, 0, 7, 0); }));
        pillRow.Children.Add(new TextBlock { Text = "Preview: the sliders move, but editing the photo is coming soon", Foreground = Brushes.White, FontSize = 12 });
        pill.Child = pillRow;
        _stage.Children.Add(pill);

        var info = new TextBlock { Text = $"{p.FileName}  ·  {p.Camera}  ·  {p.ExposureText}  ·  {p.FocalLength}", FontSize = 11.5, Margin = new Thickness(16, 0, 0, 12), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom, Foreground = new SolidColorBrush(Color.FromArgb(190, 255, 255, 255)) };
        _stage.Children.Add(info);
        if (p.Rating > 0)
            _stage.Children.Add(new TextBlock { Text = p.StarsText, FontSize = 13, Margin = new Thickness(0, 0, 16, 12), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Foreground = PhotoArt.Solid("#F5A524") });
    }

    private void ShowPhoto()
    {
        var p = Photo;
        _subtitle.Text = $"{p.Title} · {p.FileName}";
        _status.Text = $"{p.Captured:MMMM d, yyyy h:mm tt}  ·  {p.SizeText} ({p.MegapixelsText})  ·  {p.Extension} {p.FileSizeText}  ·  {(p.Edited ? "has develop settings" : "no edits yet")}";
        _histogramHost.Child = Panels.Histogram(p);
        BuildLeft();
        BuildStage();
        BuildAdjustments();
        Panels.Highlight(_frames, p);
    }

    private void OnSelectionChanged() => ShowPhoto();

    /// <summary>Puts every slider back to its default, like Lightroom's Reset button.</summary>
    public void ResetAll()
    {
        foreach (var (slider, a) in _sliders) slider.Value = a.Default;
        Toaster.Show("Sliders reset. Saving develop settings is coming soon.");
    }

    // ===== Keyboard =====

    public bool HandleKeyDown(KeyEventArgs e)
    {
        if (e.OriginalSource is TextBox or ComboBox) return false;
        if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.R) { ResetAll(); return true; }
        if (Keyboard.Modifiers != ModifierKeys.None) return false;
        // Arrow keys move a focused slider; otherwise they step through the filmstrip.
        if (e.OriginalSource is Slider && e.Key is Key.Left or Key.Right or Key.Up or Key.Down) return false;
        switch (e.Key)
        {
            case Key.Right: Catalog.Selected = Catalog.Step(1); return true;
            case Key.Left: Catalog.Selected = Catalog.Step(-1); return true;
            case Key.R: Toaster.Soon("Crop & straighten"); return true;
            case Key.Q: Toaster.Soon("The healing brush"); return true;
            case Key.Y: case Key.Oem5: Toaster.Soon("Before and after views"); return true;
            case Key.Z: Toaster.Soon("Zooming"); return true;
            case Key.P: Catalog.SetFlag(Photo, PhotoFlag.Pick); Toaster.Show($"{Photo.Title} flagged as a pick."); return true;
            case Key.X: Catalog.SetFlag(Photo, PhotoFlag.Reject); Toaster.Show($"{Photo.Title} rejected."); return true;
            case Key.U: Catalog.SetFlag(Photo, PhotoFlag.None); Toaster.Show($"Flag removed from {Photo.Title}."); return true;
        }
        int digit = e.Key is >= Key.D0 and <= Key.D5 ? e.Key - Key.D0 : e.Key is >= Key.NumPad0 and <= Key.NumPad5 ? e.Key - Key.NumPad0 : -1;
        if (digit >= 0)
        {
            Catalog.SetRating(Photo, digit);
            BuildStage();
            Toaster.Show(digit == 0 ? $"Rating removed from {Photo.Title}." : $"{Photo.Title} rated {new string('★', digit)}.");
            return true;
        }
        return false;
    }
}

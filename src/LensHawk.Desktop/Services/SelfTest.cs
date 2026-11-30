using System.IO;
using System.Windows;
using System.Windows.Threading;
using LensHawk.Models;
using LensHawk.Views;

namespace LensHawk.Services;

/// <summary>
/// <c>LensHawk.exe --self-test &lt;file&gt;</c>: checks the sample catalog (photos, collections, folders, develop panels),
/// the Library's filters, sources and sorting, then opens every page in light and dark mode, shows every photo in
/// the Library grid and in Develop (checking every slider is drawn), and tries the rating, flag and label keys.
/// Writes PASS/FAIL lines to the file and exits with the number of failures. Used by CI.
/// </summary>
public static class SelfTest
{
    public static string? OutputFile { get; set; }
    public static bool IsRunning => OutputFile != null;

    private static readonly List<string> Lines = [];
    private static int _failures;

    public static void RecordUnhandled(Exception ex) => Fail("unhandled", new Exception(ex.ToString().Replace(Environment.NewLine, " | ")));

    /// <summary>Each line goes to the file straight away, so a hang or crash still leaves a trail in CI.</summary>
    private static void Write(string line)
    {
        Lines.Add(line);
        try { File.AppendAllText(OutputFile!, line + Environment.NewLine); } catch { /* best effort */ }
    }

    private static void Pass(string what) => Write($"PASS  {what}");

    private static void Fail(string what, Exception ex)
    {
        _failures++;
        Write($"FAIL  {what}: {ex.GetType().Name}: {ex.Message}");
    }

    /// <summary>Called at startup: clears the output file and, if the run hangs, writes what it was doing and exits.</summary>
    public static void StartWatchdog()
    {
        try { File.WriteAllText(OutputFile!, ""); } catch { /* best effort */ }
        _watchdog = new System.Threading.Timer(_ =>
        {
            try { File.AppendAllText(OutputFile!, $"FAIL  watchdog: still running after 4 minutes (last step: {_current})" + Environment.NewLine); } catch { }
            Environment.Exit(99);
        }, null, TimeSpan.FromMinutes(4), Timeout.InfiniteTimeSpan);
    }

    private static System.Threading.Timer? _watchdog;
    private static volatile string _current = "starting up";

    private static async Task Check(string what, Func<Task> action)
    {
        _current = what;
        try { await action(); Pass(what); }
        catch (Exception ex) { Fail(what, ex); }
    }

    private static Task Check(string what, Action action) => Check(what, () => { action(); return Task.CompletedTask; });

    private static void Expect(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    public static Task Idle() => Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;

    private static async Task<DevelopView> OpenInDevelop(MainWindow window, Photo photo)
    {
        window.OpenPhoto(photo);
        await Idle();
        var view = window.CurrentPage as DevelopView ?? throw new InvalidOperationException("Develop not shown");
        Expect(view.Photo == photo, $"opened {photo.Title} but Develop shows {view.Photo.Title}");
        return view;
    }

    private static async Task<LibraryView> OpenLibrary(MainWindow window)
    {
        window.GoTo("library", force: true);
        await Idle();
        return window.CurrentPage as LibraryView ?? throw new InvalidOperationException("Library not shown");
    }

    private static PresentationSource? _source;

    /// <summary>A key press as Library and Develop receive it (no modifier keys held).</summary>
    private static System.Windows.Input.KeyEventArgs KeyPress(System.Windows.Input.Key key) =>
        new(System.Windows.Input.Keyboard.PrimaryDevice, _source!, 0, key) { RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent };

    public static async Task<int> RunAsync(MainWindow window)
    {
        Write($"LensHawk {App.VersionText} self-test, {DateTime.Now:yyyy-MM-dd h:mm tt}");
        var photos = SampleLibrary.Photos;
        _source = PresentationSource.FromVisual(window);

        await Check("sample catalog", () =>
        {
            Expect(photos.Count >= 20, $"only {photos.Count} photos");
            Expect(photos.Select(p => p.FileName).Distinct().Count() == photos.Count, "two photos share a file name");
            Expect(photos.All(p => p.Width > 0 && p.Height > 0 && p.Bytes > 0 && p.Keywords.Length > 0), "a photo is missing its size or keywords");
            Expect(photos.All(p => p.Rating is >= 0 and <= 5), "a rating is outside 0–5");
            Expect(photos.All(p => p.Label == null || Labels.HexFor(p.Label) != null), "unknown color label");
            Expect(photos.Any(p => p.IsRaw) && photos.Any(p => !p.IsRaw), "needs RAW and JPEG photos");
            Expect(photos.Any(p => p.IsPortrait), "needs a portrait photo");
            Expect(photos.Any(p => p.Flag == PhotoFlag.Reject) && photos.Any(p => p.Flag == PhotoFlag.Pick), "needs picks and rejects");
            foreach (var scene in Enum.GetValues<Scene>()) Expect(photos.Any(p => p.Scene == scene), $"no {scene} photo");
        });

        await Check("collections and folders", () =>
        {
            Expect(SampleLibrary.Collections.Sum(c => c.Count) == photos.Count, "every photo should be in exactly one collection");
            Expect(SampleLibrary.Collections.All(c => c.Count >= 4), "a collection has fewer than 4 photos");
            Expect(SampleLibrary.SmartCollections.All(c => c.Count > 0), "an empty smart collection");
            Expect(SampleLibrary.Folders.Sum(f => f.Count) == photos.Count, "folders don't add up");
        });

        await Check("pictures and histograms draw", () =>
        {
            foreach (var p in photos)
            {
                var img = Views.PhotoArt.Picture(p);
                Expect(img.Width > 0 && Math.Abs(img.Width / img.Height - p.Aspect) < 0.02, $"{p.Title}: picture is {img.Width}×{img.Height}");
                Expect(Views.PhotoArt.Histogram(p).Width > 0, $"{p.Title}: no histogram");
            }
        });

        await Check("develop panels", () =>
        {
            Expect(DevelopPanels.All.Select(p => p.Key).Distinct().Count() == DevelopPanels.All.Count, "duplicate panel keys");
            Expect(DevelopPanels.SliderCount >= 60, $"only {DevelopPanels.SliderCount} sliders");
            foreach (var panel in DevelopPanels.All)
                foreach (var a in panel.Adjustments)
                    Expect(a.Min < a.Max && a.Default >= a.Min && a.Default <= a.Max, $"{panel.Title} › {a.Name}: default {a.Default} outside {a.Min}…{a.Max}");
            foreach (var p in photos)
                for (int i = 0; i < DevelopPanels.All[0].Adjustments.Count; i++)
                {
                    var a = DevelopPanels.All[0].Adjustments[i];
                    double v = DevelopPanels.ValueFor(p, DevelopPanels.All[0], i);
                    Expect(v >= a.Min && v <= a.Max, $"{p.Title}: {a.Name} {v} out of range");
                }
            Expect(DevelopPanels.All[0].Adjustments.First(a => a.Name == "Exposure").Format(0.35) == "+0.35", "exposure format");
        });

        await Check("filters and sorting", () =>
        {
            Catalog.Reset();
            foreach (var f in Catalog.Filters)
            {
                Catalog.Filter = f;
                var shown = Catalog.Shown;
                Expect(shown.All(p => Catalog.Passes(p, f)), $"{f} shows a photo it shouldn't");
                Expect(shown.Count == photos.Count(p => Catalog.Passes(p, f)), $"{f} is missing photos");
            }
            Catalog.Filter = "All";
            foreach (var s in Catalog.Sorts)
            {
                Catalog.Sort = s;
                Expect(Catalog.Shown.Count == photos.Count, $"sorting by {s} lost photos");
            }
            Catalog.Sort = "Rating";
            var r = Catalog.Shown;
            Expect(r.Zip(r.Skip(1)).All(x => x.First.Rating >= x.Second.Rating), "rating sort");
            Catalog.Reset();
        });

        foreach (var mode in new[] { AppTheme.Light, AppTheme.Dark })
        {
            App.ApplyTheme(mode);
            foreach (var module in ModuleCatalog.All)
                await Check($"{mode}: open {module.Title}", async () =>
                {
                    window.GoTo(module.Key, force: true);
                    await Idle();
                    Expect(window.CurrentPage != null, "no page");
                });

            await Check($"{mode}: Library shows every photo", async () =>
            {
                Catalog.Reset();
                var lib = await OpenLibrary(window);
                Expect(lib.CellsShown == photos.Count, $"{lib.CellsShown} photos in the grid, expected {photos.Count}");
            });

            await Check($"{mode}: Develop shows every photo", async () =>
            {
                foreach (var p in photos)
                {
                    var dev = await OpenInDevelop(window, p);
                    Expect(dev.SlidersShown == DevelopPanels.SliderCount, $"{p.Title}: {dev.SlidersShown} sliders, expected {DevelopPanels.SliderCount}");
                    Expect(p.Edited == dev.ChangedSliders > 0, $"{p.Title}: edited is {p.Edited} but {dev.ChangedSliders} sliders are changed");
                }
            });
        }
        App.ApplyTheme(AppTheme.Light);

        await Check("Library: sources", async () =>
        {
            Catalog.Reset();
            var lib = await OpenLibrary(window);
            foreach (var c in SampleLibrary.Collections.Concat(SampleLibrary.SmartCollections))
            {
                lib.SetSource(c.Name);
                await Idle();
                Expect(lib.CellsShown == c.Count, $"{c.Name}: {lib.CellsShown} shown, expected {c.Count}");
            }
            foreach (var (path, count) in SampleLibrary.Folders)
            {
                lib.SetSource(Catalog.FolderPrefix + path);
                await Idle();
                Expect(lib.CellsShown == count, $"{path}: {lib.CellsShown} shown, expected {count}");
            }
            lib.SetSource(Catalog.AllPhotographs);
            lib.SetFilter("Picks");
            await Idle();
            Expect(lib.CellsShown == photos.Count(p => p.Flag == PhotoFlag.Pick), "Picks filter in the grid");
            lib.SetFilter("All");
        });

        await Check("Library: rating, flag and label keys", async () =>
        {
            Catalog.Reset();
            var lib = await OpenLibrary(window);
            var p = Catalog.Selected;
            int rating = p.Rating; var flag = p.Flag; var label = p.Label;
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.D3)) && p.Rating == 3, "3 should rate ★★★");
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.D0)) && p.Rating == 0, "0 should clear the rating");
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.X)) && p.Flag == PhotoFlag.Reject, "X should reject");
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.P)) && p.Flag == PhotoFlag.Pick, "P should pick");
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.U)) && p.Flag == PhotoFlag.None, "U should unflag");
            string? before = p.Label;
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.D8)) && p.Label == (before == "Green" ? null : "Green"), "8 should toggle the green label");
            Expect(lib.HandleKeyDown(KeyPress(System.Windows.Input.Key.Right)) && Catalog.Selected != p, "→ should move to the next photo");
            await Idle();
            p.Rating = rating; p.Flag = flag; p.Label = label;
            Catalog.Reset();
        });

        await Check("Develop: reset and next photo", async () =>
        {
            var p = photos.First(x => x.Edited);
            var dev = await OpenInDevelop(window, p);
            Expect(dev.ChangedSliders > 0, "edited photo shows no changes");
            dev.ResetAll();
            Expect(dev.ChangedSliders == 0, $"{dev.ChangedSliders} sliders still changed after Reset");
            Expect(dev.HandleKeyDown(KeyPress(System.Windows.Input.Key.Right)), "→ not handled");
            await Idle();
            Expect(Catalog.Selected != p && dev.Photo == Catalog.Selected, "→ didn't move to the next photo");
            Catalog.Reset();
        });

        Write(_failures == 0 ? "All checks passed." : $"{_failures} check(s) failed.");
        _watchdog?.Dispose();
        return _failures;
    }
}

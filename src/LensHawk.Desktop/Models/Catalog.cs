namespace LensHawk.Models;

/// <summary>
/// What the Library is looking at: the source (all photos, the previous import, a folder or a collection), the filter,
/// the sort order and the selected photo. Shared by Library, Develop and the sidebar, and kept while the app runs.
/// </summary>
public static class Catalog
{
    public const string AllPhotographs = "All Photographs";
    public const string PreviousImport = "Previous Import";
    public const string FolderPrefix = "folder:";

    public static readonly string[] Filters = ["All", "Picks", "Rated", "Edited", "Rejected"];
    public static readonly string[] Sorts = ["Capture time", "File name", "Rating", "Imported"];

    public static string Source { get; set; } = AllPhotographs;
    public static string Filter { get; set; } = "All";
    public static string Sort { get; set; } = "Capture time";
    /// <summary>Width of a grid thumbnail in pixels (the Library's size slider).</summary>
    public static double ThumbSize { get; set; } = 184;

    private static Photo _selected = SampleLibrary.Photos[0];
    public static Photo Selected
    {
        get => _selected;
        set { if (_selected != value) { _selected = value; SelectionChanged?.Invoke(); } }
    }

    /// <summary>Raised when the selected photo changes.</summary>
    public static event Action? SelectionChanged;
    /// <summary>Raised when a rating, flag or label changes.</summary>
    public static event Action<Photo>? PhotoChanged;

    public static void Reset()
    {
        Source = AllPhotographs;
        Filter = "All";
        Sort = "Capture time";
        ThumbSize = 184;
        _selected = SampleLibrary.Photos[0];
    }

    public static string SourceTitle => Source.StartsWith(FolderPrefix) ? Source[FolderPrefix.Length..].Split('/').Last() : Source;

    public static IEnumerable<Photo> SourcePhotos
    {
        get
        {
            if (Source == AllPhotographs) return SampleLibrary.Photos;
            if (Source == PreviousImport) return SampleLibrary.RecentImports.Take(8);
            if (Source.StartsWith(FolderPrefix)) return SampleLibrary.Photos.Where(p => p.Folder == Source[FolderPrefix.Length..]);
            return SampleLibrary.FindCollection(Source)?.Photos ?? SampleLibrary.Photos;
        }
    }

    public static bool Passes(Photo p, string filter) => filter switch
    {
        "Picks" => p.Flag == PhotoFlag.Pick,
        "Rated" => p.Rating > 0,
        "Edited" => p.Edited,
        "Rejected" => p.Flag == PhotoFlag.Reject,
        _ => true,
    };

    /// <summary>The photos in the grid and filmstrip, in order.</summary>
    public static List<Photo> Shown
    {
        get
        {
            var list = SourcePhotos.Where(p => Passes(p, Filter));
            list = Sort switch
            {
                "File name" => list.OrderBy(p => p.FileName),
                "Rating" => list.OrderByDescending(p => p.Rating).ThenBy(p => p.Captured),
                "Imported" => list.OrderByDescending(p => p.Imported),
                _ => list.OrderBy(p => p.Captured),
            };
            return list.ToList();
        }
    }

    public static void SetRating(Photo p, int stars)
    {
        p.Rating = Math.Clamp(stars, 0, 5);
        PhotoChanged?.Invoke(p);
    }

    public static void SetFlag(Photo p, PhotoFlag flag)
    {
        p.Flag = flag;
        PhotoChanged?.Invoke(p);
    }

    public static void SetLabel(Photo p, string? label)
    {
        p.Label = p.Label == label ? null : label;
        PhotoChanged?.Invoke(p);
    }

    /// <summary>The photo before or after the selected one in <see cref="Shown"/> (wraps at neither end).</summary>
    public static Photo Step(int delta)
    {
        var shown = Shown;
        if (shown.Count == 0) return Selected;
        int i = shown.IndexOf(Selected);
        if (i < 0) return shown[0];
        return shown[Math.Clamp(i + delta, 0, shown.Count - 1)];
    }
}

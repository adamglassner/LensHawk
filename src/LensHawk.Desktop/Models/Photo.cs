namespace LensHawk.Models;

/// <summary>Pick / reject flag, like Lightroom's P and X keys.</summary>
public enum PhotoFlag { None, Pick, Reject }

/// <summary>What the drawn stand-in picture shows (the shell has no real photos yet).</summary>
public enum Scene { Mountains, Lake, Forest, Desert, City, Beach, Field, Snow }

/// <summary>A photo in the catalog: file details, camera settings (EXIF), rating, flag, color label and keywords.
/// Ratings, flags and labels can be changed in the shell (in memory only); everything else is read-only.</summary>
public sealed class Photo
{
    public required string FileName { get; init; }
    public required string Title { get; init; }
    /// <summary>Folder path in the catalog, e.g. "Pictures/2026/Utah trip".</summary>
    public required string Folder { get; init; }
    /// <summary>Name of the (regular) collection the photo is in.</summary>
    public required string Collection { get; init; }
    public required Scene Scene { get; init; }
    public DateTime Captured { get; init; }
    public DateTime Imported { get; init; }
    public string Camera { get; init; } = "";
    public string Lens { get; init; } = "";
    public int Iso { get; init; } = 100;
    public string Shutter { get; init; } = "1/250";
    public string Aperture { get; init; } = "f/8";
    public string FocalLength { get; init; } = "35 mm";
    public int Width { get; init; } = 6000;
    public int Height { get; init; } = 4000;
    public long Bytes { get; init; }
    public string Location { get; init; } = "";
    public string[] Keywords { get; init; } = [];
    /// <summary>Has develop settings (shows the "edited" badge).</summary>
    public bool Edited { get; init; }
    /// <summary>Colors of the drawn picture: sky top, sky bottom, land and sun.</summary>
    public string SkyTop { get; init; } = "#1E3A5F";
    public string SkyBottom { get; init; } = "#F59E0B";
    public string Land { get; init; } = "#3B2A1A";
    public string Sun { get; init; } = "#FFE7A8";

    // Changeable in the shell
    public int Rating { get; set; }
    public PhotoFlag Flag { get; set; }
    /// <summary>Color label name ("Red", "Yellow", "Green", "Blue", "Purple") or null.</summary>
    public string? Label { get; set; }

    public string Extension => System.IO.Path.GetExtension(FileName).TrimStart('.').ToUpperInvariant();
    public bool IsRaw => Extension is "CR3" or "NEF" or "ARW" or "RAF" or "DNG";
    public bool IsPortrait => Height > Width;
    public double Aspect => (double)Width / Height;
    public string SizeText => $"{Width:N0} × {Height:N0}";
    public string MegapixelsText => $"{Width * (double)Height / 1_000_000:0.#} MP";
    public string ExposureText => $"{Shutter} sec at {Aperture}, ISO {Iso}";
    public string FileSizeText => Bytes >= 1_000_000 ? $"{Bytes / 1_000_000.0:0.#} MB" : $"{Bytes / 1000.0:0} KB";
    public string StarsText => Rating == 0 ? "" : new string('★', Rating);
}

/// <summary>A collection in the Library's Collections panel. Smart collections pick their photos with a rule.</summary>
public sealed class PhotoCollection
{
    public required string Name { get; init; }
    public required string Glyph { get; init; }
    public string Color { get; init; } = "#F5A524";
    public bool Smart { get; init; }
    public string Description { get; init; } = "";
    /// <summary>Which photos are in it.</summary>
    public required Func<Photo, bool> Contains { get; init; }

    public IEnumerable<Photo> Photos => SampleLibrary.Photos.Where(Contains);
    public int Count => Photos.Count();
}

/// <summary>A color label: name and swatch color.</summary>
public sealed record ColorLabel(string Name, string Hex);

public static class Labels
{
    public static readonly IReadOnlyList<ColorLabel> All =
    [
        new("Red", "#E5484D"), new("Yellow", "#F5C518"), new("Green", "#30A46C"), new("Blue", "#3E8EF7"), new("Purple", "#8E4EC6"),
    ];

    public static string? HexFor(string? name) => All.FirstOrDefault(l => l.Name == name)?.Hex;
}

public static class When
{
    public static string Ago(DateTime d)
    {
        var span = DateTime.Now - d;
        if (span.TotalMinutes < 1) return "Just now";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
        if (d.Date == DateTime.Today) return "Today, " + d.ToString("h:mm tt");
        if (d.Date == DateTime.Today.AddDays(-1)) return "Yesterday, " + d.ToString("h:mm tt");
        if (span.TotalDays < 7) return d.ToString("dddd, h:mm tt");
        return d.Year == DateTime.Today.Year ? d.ToString("MMM d") : d.ToString("MMM d, yyyy");
    }
}

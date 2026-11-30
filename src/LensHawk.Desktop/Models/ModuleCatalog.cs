namespace LensHawk.Models;

/// <summary>
/// Every section of LensHawk. Home, Library and Develop have their own preview pages; everything else uses the
/// generic ComingSoonView built from this data. Add a module here and it appears in the sidebar automatically.
/// </summary>
public static class ModuleCatalog
{
    public static readonly ModuleInfo Home = new()
    {
        Key = "home", Title = "Home", Glyph = Ic.Home, IsComingSoon = false,
        Tagline = "Recent imports, collections and what's in this preview.",
    };

    public static readonly ModuleInfo Library = new()
    {
        Key = "library", Title = "Library", Glyph = Ic.Images, IsComingSoon = false,
        Tagline = "Browse, rate, flag and label your photos; folders and collections. (G)",
    };

    public static readonly ModuleInfo Develop = new()
    {
        Key = "develop", Title = "Develop", Glyph = Ic.Sliders, IsComingSoon = false,
        Tagline = "Edit a photo: Basic, Tone Curve, Color Mixer, Color Grading, Detail and more. (D)",
    };

    public static readonly IReadOnlyList<ModuleInfo> Sidebar =
    [
        Home,
        Library,
        Develop,
        new()
        {
            Key = "import", Title = "Import", Glyph = Ic.Import,
            Tagline = "Bring in photos from folders, memory cards, cameras and phones.",
            Description = "Import from a folder, a memory card, a camera or a phone. Choose to add photos where they are, copy them into your Pictures folder (organized by date) or move them, skip duplicates, rename files as they come in, back them up to a second drive, and apply keywords, metadata and a develop preset on the way in. Imports can watch a folder and pull new photos in automatically.",
            PrimaryAction = "Import photos",
            Kpis = ["Imported", "Duplicates skipped", "Backed up"],
            Columns = ["Source", "Photos", "Destination", "Imported"],
            Features =
            [
                "Add, copy or move photos",
                "Memory cards, cameras and phones",
                "Organize copies by date",
                "Skip suspected duplicates",
                "Rename files on import",
                "Second copy to a backup drive",
                "Apply keywords, metadata and presets",
                "Watched folders (auto import)",
            ],
        },
        new()
        {
            Key = "people", Title = "People", Glyph = Ic.People,
            Tagline = "Find faces and browse your library by who's in the photo.",
            Description = "LensHawk finds faces in your photos on your own computer (nothing is uploaded), groups the ones that look alike, and lets you name them. Then you can browse by person, find photos with two people together, and use names in smart collections and keywords.",
            PrimaryAction = "Find faces",
            Kpis = ["People", "Named", "Unnamed faces"],
            Columns = ["Person", "Photos", "Last seen", "Confirmed"],
            Features =
            [
                "Face detection on your own computer",
                "Name people and confirm suggestions",
                "Merge and split groups",
                "Photos with two or more people",
                "People in smart collections",
                "Private: nothing leaves your PC",
            ],
        },
        new()
        {
            Key = "map", Title = "Map", Glyph = Ic.Pin,
            Tagline = "See where your photos were taken and geotag the rest.",
            Description = "Photos with GPS locations appear on a map, clustered by place. Drag photos without a location onto the map to geotag them, match them to a GPS track log from a hike or drive, and save favorite places. Location names (city, state, country) fill in the metadata automatically.",
            PrimaryAction = "Show on map",
            Kpis = ["Photos with GPS", "Places", "Saved locations"],
            Columns = ["Place", "Photos", "First visit", "Last visit"],
            Features =
            [
                "GPS locations from your camera or phone",
                "Drag photos onto the map to geotag",
                "Match photos to GPX track logs",
                "Saved locations and private areas",
                "Fill in city, state and country",
                "Road, satellite and terrain maps",
            ],
        },
        new()
        {
            Key = "book", Title = "Book", Glyph = Ic.Document,
            Tagline = "Design photo books with ready-made layouts.",
            Description = "Turn a collection into a photo book: pick a size, let LensHawk lay out the pages automatically, then swap photos, change page templates, and add captions and text. Export the finished book as a PDF for any print shop, or send it to PageHawk for more control over the layout.",
            PrimaryAction = "New book",
            Kpis = ["Books", "Pages", "Photos used"],
            Columns = ["Book", "Size", "Pages", "Changed"],
            Features =
            [
                "Auto layout from a collection",
                "Page templates and spreads",
                "Captions and text styles",
                "Cover designer",
                "Export to PDF for print shops",
                "Open in PageHawk",
            ],
        },
        new()
        {
            Key = "slideshow", Title = "Slideshow", Glyph = Ic.Play,
            Tagline = "Play collections as slideshows with music and transitions.",
            Description = "Play any collection full screen with crossfades and pan-and-zoom, music from DiscHawk or your own files (timed to the music if you like), title and end slides and captions. Save slideshows to play again, or export them as a video for ClipHawk, CastHawk or sharing.",
            PrimaryAction = "Play slideshow",
            Kpis = ["Slideshows", "Photos", "Running time"],
            Columns = ["Slideshow", "Photos", "Length", "Changed"],
            Features =
            [
                "Crossfades and pan-and-zoom",
                "Music, timed to the beat",
                "Title and end slides",
                "Captions from metadata",
                "Export to video (MP4)",
                "Play on CastHawk",
            ],
        },
        new()
        {
            Key = "print", Title = "Print", Glyph = Ic.Print,
            Tagline = "Print photos, contact sheets and picture packages.",
            Description = "Print single photos at any size with print sharpening and color management (soft-proof how they'll look on your paper first), lay out contact sheets and picture packages (one 5×7 and four wallets, for example), and add borders, captions and an identity plate. PrintHawk handles more involved print layouts.",
            PrimaryAction = "Print",
            Kpis = ["Print jobs", "Templates", "Printers"],
            Columns = ["Layout", "Paper", "Printer", "Printed"],
            Features =
            [
                "Single photos at any size",
                "Contact sheets and picture packages",
                "Print sharpening",
                "Soft proofing with printer profiles",
                "Borders, captions and identity plate",
                "Print to PDF or JPEG",
            ],
        },
        new()
        {
            Key = "web", Title = "Web gallery", Glyph = Ic.Web,
            Tagline = "Build web galleries and publish them to your own server.",
            Description = "Make a web gallery from a collection with a choice of layouts (grid, square, track, slideshow), add a title, contact info and watermark, preview it in the browser, then upload it to your own web server with ShoreDrop or save it to a folder. No account or subscription needed.",
            PrimaryAction = "New gallery",
            Kpis = ["Galleries", "Photos", "Published"],
            Columns = ["Gallery", "Layout", "Photos", "Published"],
            Features =
            [
                "Grid, square, track and slideshow layouts",
                "Titles, captions and contact info",
                "Watermarks",
                "Preview in your browser",
                "Upload with ShoreDrop (FTP/SFTP)",
                "Self-hosted: no account needed",
            ],
        },
        new()
        {
            Key = "export", Title = "Export & share", Glyph = Ic.Export,
            Tagline = "Export finished photos as JPEG, PNG, TIFF, HEIC or DNG.",
            Description = "Export one photo or a whole collection with your develop settings applied: choose the format and quality, resize for the web or print, sharpen for screen or paper, add a watermark, rename the files, and strip location or other metadata. Save your choices as export presets, and send photos straight to PixelHawk or other apps.",
            PrimaryAction = "Export",
            Kpis = ["Exported", "Presets", "Watermarks"],
            Columns = ["Preset", "Format", "Size", "Last used"],
            Features =
            [
                "JPEG, PNG, TIFF, HEIC, AVIF and DNG",
                "Resize and output sharpening",
                "Watermarks (text or logo)",
                "Rename files on export",
                "Remove location and other metadata",
                "Export presets",
                "Edit in PixelHawk",
            ],
        },
    ];

    public static readonly ModuleInfo Settings = new()
    {
        Key = "settings", Title = "Settings", Glyph = Ic.Settings,
        Tagline = "Appearance, catalog, previews, import defaults and more.",
        Description = "Choose light or dark mode, where the catalog lives and how often it's backed up, preview size and quality, the cache, import defaults (file naming, folders, presets), RAW defaults and camera profiles, GPU acceleration, keyboard shortcuts (with a Lightroom layout), and which external editor (PixelHawk by default) opens photos.",
        PrimaryAction = "Save",
        Columns = ["Setting", "Value"],
        Features =
        [
            "Light, dark or match Windows",
            "Catalog location and backups",
            "Preview size, quality and cache",
            "Import defaults and file naming",
            "RAW defaults and camera profiles",
            "GPU acceleration",
            "Keyboard shortcuts with a Lightroom layout",
            "External editor (PixelHawk)",
        ],
    };

    public static IEnumerable<ModuleInfo> All => Sidebar.Append(Settings);

    public static ModuleInfo? Find(string key) => All.FirstOrDefault(m => m.Key == key);
}

namespace LensHawk.Models;

/// <summary>
/// The sample catalog the shell shows: 24 made-up photos in four collections, with camera settings, ratings, flags,
/// labels and keywords. The pictures themselves are drawn by <see cref="Views.PhotoArt"/>. Importing your own photos
/// is coming soon. The people and places are made up.
/// </summary>
public static class SampleLibrary
{
    public const string Landscapes = "Landscapes";
    public const string RoadTrip = "Utah road trip";
    public const string Family = "Family";
    public const string CityNights = "City nights";

    private static readonly string[] Cameras = ["Canon EOS R6 Mark II", "Nikon Z6 III", "Sony α7 IV", "Fujifilm X-T5", "Pixel 9 Pro"];
    private static readonly string[] Lenses = ["RF 24–70mm F2.8 L", "NIKKOR Z 35mm f/1.4", "FE 70–200mm F4 G", "XF 16–55mm F2.8", "Main camera 6.9 mm"];
    private static readonly string[] Extensions = ["CR3", "NEF", "ARW", "RAF", "JPG"];

    public static readonly IReadOnlyList<Photo> Photos = Build();

    private static List<Photo> Build()
    {
        // Title, collection, scene, sky top, sky bottom, land, rating, flag, label, keywords, location
        var rows = new (string Title, string Coll, Scene Scene, string Top, string Bottom, string Land, int Rating, PhotoFlag Flag, string? Label, string[] Keys, string Place)[]
        {
            ("Mountain dawn", Landscapes, Scene.Mountains, "#1E3A5F", "#F59E0B", "#2B2233", 5, PhotoFlag.Pick, "Yellow", ["mountains", "sunrise"], "Teton Range, Wyoming"),
            ("Mirror lake", Landscapes, Scene.Lake, "#0C4A6E", "#7DD3FC", "#1F3B2E", 4, PhotoFlag.Pick, null, ["lake", "reflection"], "Lake Wren, Montana"),
            ("Pine ridge", Landscapes, Scene.Forest, "#14532D", "#BEF264", "#0F2A18", 3, PhotoFlag.None, "Green", ["forest", "pines"], "Pine Ridge Trail"),
            ("Foggy valley", Landscapes, Scene.Mountains, "#475569", "#CBD5E1", "#334155", 4, PhotoFlag.None, null, ["fog", "valley"], "Cedar Valley"),
            ("Alpine meadow", Landscapes, Scene.Field, "#2563EB", "#BAE6FD", "#3F6212", 2, PhotoFlag.None, null, ["meadow", "wildflowers"], "Larch Pass"),
            ("First snow", Landscapes, Scene.Snow, "#1E293B", "#E2E8F0", "#F1F5F9", 5, PhotoFlag.Pick, "Blue", ["snow", "winter"], "Silver Peak"),
            ("Desert road", RoadTrip, Scene.Desert, "#7C2D12", "#FDE68A", "#9A3412", 4, PhotoFlag.Pick, null, ["road", "desert"], "Highway 24, Utah"),
            ("Red rocks", RoadTrip, Scene.Desert, "#B45309", "#FDBA74", "#7F1D1D", 3, PhotoFlag.None, "Red", ["canyon", "sandstone"], "Capitol Reef, Utah"),
            ("Canyon light", RoadTrip, Scene.Mountains, "#9A3412", "#FCD34D", "#431407", 5, PhotoFlag.Pick, "Yellow", ["canyon", "golden hour"], "Bryce Canyon, Utah"),
            ("Motel sign", RoadTrip, Scene.City, "#312E81", "#F472B6", "#111827", 2, PhotoFlag.None, null, ["neon", "motel"], "Torrey, Utah"),
            ("Salt flats", RoadTrip, Scene.Snow, "#38BDF8", "#F8FAFC", "#E5E7EB", 0, PhotoFlag.Reject, null, ["salt flats"], "Bonneville, Utah"),
            ("Arches at dusk", RoadTrip, Scene.Desert, "#4C1D95", "#FB923C", "#7C2D12", 4, PhotoFlag.None, null, ["arch", "dusk"], "Moab, Utah"),
            ("Backyard cookout", Family, Scene.Field, "#0EA5E9", "#FEF9C3", "#4D7C0F", 3, PhotoFlag.None, "Green", ["family", "summer"], "Home"),
            ("Beach day", Family, Scene.Beach, "#0284C7", "#BAE6FD", "#FDE68A", 4, PhotoFlag.Pick, null, ["beach", "family"], "Gull Point Beach"),
            ("Autumn walk", Family, Scene.Forest, "#7C2D12", "#FB923C", "#431407", 3, PhotoFlag.None, null, ["autumn", "family"], "Maple Park"),
            ("Pumpkin patch", Family, Scene.Field, "#F97316", "#FED7AA", "#7C2D12", 2, PhotoFlag.None, "Purple", ["autumn", "pumpkins"], "Hollow Farm"),
            ("Holiday lights", Family, Scene.City, "#14532D", "#EF4444", "#0B1F14", 5, PhotoFlag.Pick, "Red", ["holidays", "lights"], "Home"),
            ("Sledding hill", Family, Scene.Snow, "#64748B", "#F1F5F9", "#E2E8F0", 1, PhotoFlag.Reject, null, ["snow", "family"], "Ridge Park"),
            ("Downtown rain", CityNights, Scene.City, "#0F172A", "#38BDF8", "#020617", 4, PhotoFlag.Pick, "Blue", ["rain", "street"], "Harbor City"),
            ("Night market", CityNights, Scene.City, "#1E1B4B", "#F97316", "#0C0A1F", 3, PhotoFlag.None, null, ["market", "night"], "Harbor City"),
            ("Harbor lights", CityNights, Scene.Lake, "#0F172A", "#6366F1", "#0B1120", 4, PhotoFlag.None, "Blue", ["harbor", "night"], "Harbor City"),
            ("Skyline", CityNights, Scene.City, "#3B0764", "#FBBF24", "#120321", 5, PhotoFlag.Pick, null, ["skyline", "sunset"], "Harbor City"),
            ("Pier sunset", CityNights, Scene.Beach, "#4C1D95", "#FB7185", "#1E1B4B", 3, PhotoFlag.None, null, ["pier", "sunset"], "Gull Point"),
            ("Late train", CityNights, Scene.City, "#020617", "#A855F7", "#000000", 0, PhotoFlag.None, null, ["train", "night"], "Harbor City"),
        };

        var list = new List<Photo>();
        var start = new DateTime(2026, 6, 14, 6, 42, 0);
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            int cam = i % Cameras.Length;
            bool phone = cam == 4;
            bool portrait = i % 7 == 3;
            int w = phone ? 4080 : cam == 3 ? 7728 : 6000, h = phone ? 3072 : cam == 3 ? 5152 : 4000;
            var captured = start.AddDays(i * 6.3).AddMinutes(i * 37 % 300);
            string year = captured.Year.ToString();
            list.Add(new Photo
            {
                FileName = $"{(phone ? "PXL" : "DSC")}_{4120 + i * 7:0000}.{(phone ? "JPG" : Extensions[cam])}",
                Title = r.Title,
                Folder = $"Pictures/{year}/{r.Coll}",
                Collection = r.Coll,
                Scene = r.Scene,
                Captured = captured,
                Imported = new DateTime(2026, 11, 28, 19, 5, 0).AddMinutes(-i * 41),
                Camera = Cameras[cam],
                Lens = Lenses[cam],
                Iso = new[] { 100, 200, 400, 800, 1600, 3200 }[i % 6],
                Shutter = new[] { "1/250", "1/125", "1/60", "1/1000", "1/500", "1/30" }[i % 6],
                Aperture = new[] { "f/2.8", "f/4", "f/8", "f/1.8", "f/5.6", "f/11" }[i % 6],
                FocalLength = new[] { "35 mm", "50 mm", "24 mm", "85 mm", "200 mm", "16 mm" }[i % 6],
                Width = portrait ? h : w,
                Height = portrait ? w : h,
                Bytes = phone ? 4_100_000 + i * 90_000 : 24_000_000 + i * 410_000,
                Location = r.Place,
                Keywords = r.Keys,
                Edited = i % 3 != 1,
                SkyTop = r.Top, SkyBottom = r.Bottom, Land = r.Land,
                Rating = r.Rating, Flag = r.Flag, Label = r.Label,
            });
        }
        return list;
    }

    public static readonly IReadOnlyList<PhotoCollection> Collections =
    [
        new() { Name = Landscapes, Glyph = Ic.Mountain, Color = "#3E8EF7", Description = "Mountains, lakes, forests and snow", Contains = p => p.Collection == Landscapes },
        new() { Name = RoadTrip, Glyph = Ic.Globe, Color = "#F97316", Description = "Six days through southern Utah", Contains = p => p.Collection == RoadTrip },
        new() { Name = Family, Glyph = Ic.People, Color = "#30A46C", Description = "Cookouts, beach days and holidays", Contains = p => p.Collection == Family },
        new() { Name = CityNights, Glyph = Ic.Lightbulb, Color = "#8E4EC6", Description = "Harbor City after dark", Contains = p => p.Collection == CityNights },
    ];

    public static readonly IReadOnlyList<PhotoCollection> SmartCollections =
    [
        new() { Name = "Five stars", Glyph = Ic.Star, Smart = true, Description = "Rated ★★★★★", Contains = p => p.Rating == 5 },
        new() { Name = "Picks", Glyph = Ic.Flag, Smart = true, Description = "Flagged as picks", Contains = p => p.Flag == PhotoFlag.Pick },
        new() { Name = "Edited", Glyph = Ic.Sliders, Smart = true, Description = "Has develop settings", Contains = p => p.Edited },
        new() { Name = "RAW files", Glyph = Ic.Camera, Smart = true, Description = "Camera RAW (CR3, NEF, ARW, RAF)", Contains = p => p.IsRaw },
    ];

    public static PhotoCollection? FindCollection(string name) =>
        Collections.Concat(SmartCollections).FirstOrDefault(c => c.Name == name);

    /// <summary>Folders with photo counts, as the Folders panel shows them.</summary>
    public static IEnumerable<(string Path, int Count)> Folders =>
        Photos.GroupBy(p => p.Folder).OrderBy(g => g.Key).Select(g => (g.Key, g.Count()));

    public static IEnumerable<Photo> RecentImports => Photos.OrderByDescending(p => p.Imported);
}

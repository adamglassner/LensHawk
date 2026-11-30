namespace LensHawk.Models;

/// <summary>One adjustment slider in the Develop module.</summary>
public sealed class Adjustment
{
    public required string Name { get; init; }
    public double Min { get; init; } = -100;
    public double Max { get; init; } = 100;
    public double Default { get; init; }
    /// <summary>Slider step and how many decimals to show (Exposure uses 0.05 and 2 decimals).</summary>
    public double Step { get; init; } = 1;
    public int Decimals { get; init; }
    /// <summary>Optional gradient behind the track (temperature, tint, saturation), as hex stops.</summary>
    public string[]? Gradient { get; init; }
    /// <summary>Group heading shown above the slider ("White Balance", "Tone"…), or null.</summary>
    public string? Group { get; init; }

    public string Format(double v)
    {
        string s = v.ToString(Decimals == 0 ? "0" : "0." + new string('0', Decimals));
        return v > 0 && Min < 0 ? "+" + s : s;
    }
}

/// <summary>A collapsible panel on the right of Develop (Basic, Tone Curve, Color Mixer…).</summary>
public sealed class DevelopPanel
{
    public required string Key { get; init; }
    public required string Title { get; init; }
    public required string Glyph { get; init; }
    public bool OpenByDefault { get; init; }
    public List<Adjustment> Adjustments { get; } = [];
    /// <summary>Extra content the view draws (the tone curve, lens checkboxes).</summary>
    public string? Special { get; init; }
}

public static class DevelopPanels
{
    private static Adjustment A(string name, string? group = null, double min = -100, double max = 100, double def = 0, double step = 1, int dec = 0, string[]? grad = null) =>
        new() { Name = name, Group = group, Min = min, Max = max, Default = def, Step = step, Decimals = dec, Gradient = grad };

    private static readonly string[] Temp = ["#3E7BFA", "#E8E6E1", "#F4C430"];
    private static readonly string[] Tint = ["#2FA84F", "#E8E6E1", "#D040C8"];
    private static readonly string[] Sat = ["#8A8A8A", "#E5484D", "#F5C518", "#30A46C", "#3E8EF7"];

    public static readonly IReadOnlyList<DevelopPanel> All = Build();

    private static List<DevelopPanel> Build()
    {
        var basic = new DevelopPanel { Key = "basic", Title = "Basic", Glyph = Ic.Sliders, OpenByDefault = true };
        basic.Adjustments.AddRange(
        [
            A("Temp", "White Balance", grad: Temp), A("Tint", grad: Tint),
            A("Exposure", "Tone", -5, 5, step: 0.05, dec: 2), A("Contrast"), A("Highlights"), A("Shadows"), A("Whites"), A("Blacks"),
            A("Texture", "Presence"), A("Clarity"), A("Dehaze"), A("Vibrance", grad: Sat), A("Saturation", grad: Sat),
        ]);

        var curve = new DevelopPanel { Key = "curve", Title = "Tone Curve", Glyph = Ic.Curves, Special = "curve" };
        curve.Adjustments.AddRange([A("Highlights", "Regions"), A("Lights"), A("Darks"), A("Shadows")]);

        var hsl = new DevelopPanel { Key = "hsl", Title = "Color Mixer", Glyph = Ic.Color };
        string[] colors = ["Red", "Orange", "Yellow", "Green", "Aqua", "Blue", "Purple", "Magenta"];
        for (int i = 0; i < colors.Length; i++) hsl.Adjustments.Add(A(colors[i], i == 0 ? "Hue" : null));
        for (int i = 0; i < colors.Length; i++) hsl.Adjustments.Add(A(colors[i], i == 0 ? "Saturation" : null));
        for (int i = 0; i < colors.Length; i++) hsl.Adjustments.Add(A(colors[i], i == 0 ? "Luminance" : null));

        var grading = new DevelopPanel { Key = "grading", Title = "Color Grading", Glyph = Ic.Gradient };
        grading.Adjustments.AddRange(
        [
            A("Hue", "Shadows", 0, 360, 220), A("Saturation", min: 0), A("Hue", "Midtones", 0, 360, 40), A("Saturation", min: 0),
            A("Hue", "Highlights", 0, 360, 45), A("Saturation", min: 0), A("Blending", "Global", 0, 100, 50), A("Balance"),
        ]);

        var detail = new DevelopPanel { Key = "detail", Title = "Detail", Glyph = Ic.ZoomIn };
        detail.Adjustments.AddRange(
        [
            A("Amount", "Sharpening", 0, 150, 40), A("Radius", min: 0.5, max: 3, def: 1, step: 0.1, dec: 1), A("Detail", min: 0, def: 25), A("Masking", min: 0),
            A("Luminance", "Noise Reduction", 0, 100), A("Color", min: 0, def: 25),
        ]);

        var lens = new DevelopPanel { Key = "lens", Title = "Lens Corrections", Glyph = Ic.Camera, Special = "lens" };
        lens.Adjustments.AddRange([A("Distortion", "Manual"), A("Vignetting")]);

        var transform = new DevelopPanel { Key = "transform", Title = "Transform", Glyph = Ic.Frame };
        transform.Adjustments.AddRange([A("Vertical", "Perspective"), A("Horizontal"), A("Rotate", min: -10, max: 10, step: 0.1, dec: 1), A("Scale", min: 50, max: 150, def: 100)]);

        var effects = new DevelopPanel { Key = "effects", Title = "Effects", Glyph = Ic.Sparkle };
        effects.Adjustments.AddRange(
        [
            A("Amount", "Post-Crop Vignette"), A("Midpoint", min: 0, def: 50), A("Feather", min: 0, def: 50),
            A("Amount", "Grain", 0, 100), A("Size", min: 0, def: 25), A("Roughness", min: 0, def: 50),
        ]);

        var calibration = new DevelopPanel { Key = "calibration", Title = "Calibration", Glyph = Ic.Target };
        calibration.Adjustments.AddRange([A("Hue", "Red Primary"), A("Saturation"), A("Hue", "Green Primary"), A("Saturation"), A("Hue", "Blue Primary"), A("Saturation")]);

        return [basic, curve, hsl, grading, detail, lens, transform, effects, calibration];
    }

    public static int SliderCount => All.Sum(p => p.Adjustments.Count);

    /// <summary>The slider values a sample photo opens with: defaults, plus a few made-up edits on edited photos.</summary>
    public static double ValueFor(Photo photo, DevelopPanel panel, int index)
    {
        var a = panel.Adjustments[index];
        if (!photo.Edited || panel.Key != "basic") return a.Default;
        int seed = photo.FileName.Sum(c => c) + index * 17;
        return a.Name switch
        {
            "Exposure" => Math.Round((seed % 9 - 3) * 0.15, 2),
            "Highlights" => -(seed % 50) - 10,
            "Shadows" => seed % 40 + 10,
            "Vibrance" => seed % 25 + 5,
            "Clarity" => seed % 20,
            "Temp" => seed % 21 - 10,
            _ => a.Default,
        };
    }

    /// <summary>The history list for a photo: import, plus its made-up edits, newest first.</summary>
    public static IEnumerable<string> HistoryFor(Photo photo)
    {
        if (photo.Edited)
        {
            var basic = All[0];
            for (int i = basic.Adjustments.Count - 1; i >= 0; i--)
            {
                double v = ValueFor(photo, basic, i);
                if (v != basic.Adjustments[i].Default) yield return $"{basic.Adjustments[i].Name} {basic.Adjustments[i].Format(v)}";
            }
        }
        yield return $"Import ({photo.Imported:MMM d, yyyy})";
    }

    public static readonly IReadOnlyList<(string Group, string[] Names)> Presets =
    [
        ("Hawk Color", ["Natural", "Vivid landscape", "Golden hour", "Matte film", "Cool evening"]),
        ("Black & White", ["High contrast", "Soft silver", "Selenium tone"]),
        ("Portrait", ["Warm skin", "Soft light"]),
    ];
}

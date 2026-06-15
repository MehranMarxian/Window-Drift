namespace WindowDrift.Models;

public enum ArtisticMode
{
    SlowDrift,
    Bounce,
    RandomDrift
}

public sealed class AppSettings
{
    public bool Enabled { get; set; } = true;

    public int IdleDelaySeconds { get; set; } = 120;

    public decimal MovementSpeed { get; set; } = 8;

    public int BouncePadding { get; set; } = 12;

    public bool RestoreOriginalPositions { get; set; } = true;

    public bool StartWithWindows { get; set; }

    public ArtisticMode ArtisticMode { get; set; } = ArtisticMode.SlowDrift;

    public List<string> ExcludedProcesses { get; set; } =
    [
        "explorer.exe",
        "steam.exe",
        "photoshop.exe",
        "cod.exe"
    ];

    public AppSettings Clone()
    {
        return new AppSettings
        {
            Enabled = Enabled,
            IdleDelaySeconds = IdleDelaySeconds,
            MovementSpeed = MovementSpeed,
            BouncePadding = BouncePadding,
            RestoreOriginalPositions = RestoreOriginalPositions,
            StartWithWindows = StartWithWindows,
            ArtisticMode = ArtisticMode,
            ExcludedProcesses = [.. ExcludedProcesses]
        };
    }

    public void Normalize()
    {
        IdleDelaySeconds = Math.Clamp(IdleDelaySeconds, 5, 86_400);
        MovementSpeed = Math.Clamp(MovementSpeed, 1, 40);
        BouncePadding = Math.Clamp(BouncePadding, 0, 200);
        ExcludedProcesses = ExcludedProcesses
            .Select(NormalizeProcessName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string NormalizeProcessName(string value)
    {
        string name = Path.GetFileName(value.Trim());
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        return Path.HasExtension(name) ? name : $"{name}.exe";
    }
}

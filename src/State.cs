using System.Text.Json;
using System.Text.Json.Serialization;

namespace PasswordReminder;

/// <summary>Everything the app remembers. Dates are local time.</summary>
internal sealed record State
{
    public required string Fingerprint { get; init; }
    public Level Level { get; init; } = Level.Daily;
    public int Streak { get; init; }
    public int FailedAttempts { get; init; }
    public required DateTime NextDue { get; init; }

    /// <summary>Setting: hour of the day (0-23) from which a reminder may appear.</summary>
    public int ReminderHour { get; init; } = DefaultReminderHour;

    public const int DefaultReminderHour = 9;
}

internal sealed class StateStore(string directory)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    private readonly string _path = Path.Combine(directory, "state.json");

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PasswordReminder");

    /// <summary>Returns null when nothing is enrolled yet, or when the file is unreadable.</summary>
    public State? Load()
    {
        try
        {
            State? state = JsonSerializer.Deserialize<State>(File.ReadAllText(_path), Options);
            return state is { Fingerprint.Length: 4, ReminderHour: >= 0 and <= 23 } && Enum.IsDefined(state.Level)
                ? state
                : null;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return null;
        }
    }

    public void Save(State state)
    {
        // Write aside then swap, so a crash never leaves a half-written file.
        Directory.CreateDirectory(directory);
        string temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(state, Options));
        File.Move(temporary, _path, overwrite: true);
    }
}

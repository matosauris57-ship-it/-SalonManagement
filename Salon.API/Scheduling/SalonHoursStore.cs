using System.Text.Json;
using Salon.Application.Scheduling;
using Salon.Domain.Common;

namespace Salon.API.Scheduling;

/// <summary>
/// Opening hours from appsettings, overridden by App_Data/salon-hours.json when the owner saves them.
/// </summary>
public sealed class SalonHoursStore : ISalonHours
{
    private static readonly DayOfWeek[] Week =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _path;
    private readonly object _gate = new();
    private Dictionary<DayOfWeek, SalonDayHours> _days;

    public SalonHoursStore(IHostEnvironment env, IConfiguration configuration)
    {
        var folder = Path.Combine(env.ContentRootPath, "App_Data");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "salon-hours.json");
        _days = File.Exists(_path) ? ReadFileOrDefaults(configuration) : Defaults(configuration);
    }

    public SalonDayHours? Find(DayOfWeek day)
    {
        lock (_gate)
            return _days.TryGetValue(day, out var hours) ? hours : null;
    }

    public IReadOnlyList<SalonDayHours> GetWeek()
    {
        lock (_gate)
            return Week.Select(day => _days[day]).ToList();
    }

    public void Save(IReadOnlyList<SalonDayHours> week)
    {
        var next = Validate(week);
        var payload = Week.Select(day => ToFileRow(next[day])).ToList();
        var json = JsonSerializer.Serialize(payload, JsonOptions);

        lock (_gate)
        {
            File.WriteAllText(_path, json);
            _days = next;
        }
    }

    private Dictionary<DayOfWeek, SalonDayHours> ReadFileOrDefaults(IConfiguration configuration)
    {
        try
        {
            var json = File.ReadAllText(_path);
            var rows = JsonSerializer.Deserialize<List<FileRow>>(json, JsonOptions) ?? [];
            return Validate(rows.Select(ToHours).ToList());
        }
        catch
        {
            return Defaults(configuration);
        }
    }

    private static Dictionary<DayOfWeek, SalonDayHours> Defaults(IConfiguration configuration)
    {
        var configured = configuration.GetSection("SalonHours:Days").Get<List<FileRow>>();
        if (configured is { Count: > 0 })
        {
            try
            {
                return Validate(configured.Select(ToHours).ToList());
            }
            catch (DomainException)
            {
                // Fall through to the built-in week if appsettings is incomplete.
            }
        }

        return Validate(
        [
            Row(DayOfWeek.Monday, false, "09:00", "18:00"),
            Row(DayOfWeek.Tuesday, false, "09:00", "18:00"),
            Row(DayOfWeek.Wednesday, false, "09:00", "18:00"),
            Row(DayOfWeek.Thursday, false, "09:00", "18:00"),
            Row(DayOfWeek.Friday, false, "09:00", "18:00"),
            Row(DayOfWeek.Saturday, false, "09:00", "14:00"),
            Row(DayOfWeek.Sunday, true, "09:00", "14:00")
        ]);
    }

    private static Dictionary<DayOfWeek, SalonDayHours> Validate(IReadOnlyList<SalonDayHours> week)
    {
        if (week.Count != 7 || Week.Any(day => week.All(row => row.Day != day)))
        {
            throw new DomainException(
                "Salon hours must include each weekday once.",
                "Indica los siete días de la semana, sin repetir ninguno.");
        }

        foreach (var day in week)
        {
            if (day.Closed)
                continue;

            if (day.Close <= day.Open)
            {
                throw new DomainException(
                    "End time must be later than start time.",
                    $"La hora de cierre del {Spanish(day.Day)} tiene que ser posterior a la de apertura.");
            }
        }

        return week.ToDictionary(d => d.Day);
    }

    private static SalonDayHours ToHours(FileRow row)
    {
        if (!Enum.TryParse<DayOfWeek>(row.Day, ignoreCase: true, out var day))
        {
            throw new DomainException(
                "Unknown weekday.",
                "Hay un día que no reconocemos. Usa lunes a domingo.");
        }

        return new SalonDayHours(day, row.Closed, Parse(row.Open), Parse(row.Close));
    }

    private static TimeSpan Parse(string? value)
    {
        if (TimeSpan.TryParse(value, out var time) && time >= TimeSpan.Zero && time < TimeSpan.FromHours(24))
            return new TimeSpan(time.Hours, time.Minutes, 0);

        throw new DomainException(
            "Invalid opening hours.",
            "Usa horas con formato 09:00.");
    }

    private static SalonDayHours Row(DayOfWeek day, bool closed, string open, string close) =>
        new(day, closed, TimeSpan.Parse(open), TimeSpan.Parse(close));

    private static FileRow ToFileRow(SalonDayHours day) => new()
    {
        Day = day.Day.ToString(),
        Closed = day.Closed,
        Open = $"{(int)day.Open.TotalHours:00}:{day.Open.Minutes:00}",
        Close = $"{(int)day.Close.TotalHours:00}:{day.Close.Minutes:00}"
    };

    private static string Spanish(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "lunes",
        DayOfWeek.Tuesday => "martes",
        DayOfWeek.Wednesday => "miércoles",
        DayOfWeek.Thursday => "jueves",
        DayOfWeek.Friday => "viernes",
        DayOfWeek.Saturday => "sábado",
        _ => "domingo"
    };

    private sealed class FileRow
    {
        public string Day { get; set; } = "";
        public bool Closed { get; set; }
        public string Open { get; set; } = "09:00";
        public string Close { get; set; } = "18:00";
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Vex.Services;

/// <summary>How {Who} answered one kind of nudge on one day, for the yearly Wrapped.</summary>
public class NudgeTally
{
    /// <summary>Did it: "Taking a break", "Looking away", "Drinking", "Had lunch"...</summary>
    public int Done { get; set; }
    /// <summary>Brushed it off: ✕, "Later" or "Not now".</summary>
    public int Skipped { get; set; }
    /// <summary>Left it unanswered until something else replaced it.</summary>
    public int Ignored { get; set; }
}

/// <summary>One day's counts that otherwise reset at midnight (state.json only keeps today's).</summary>
public class DayTally
{
    public int Coffees { get; set; }
    /// <summary>Today's meetings as the calendar last showed them: not all-day, not declined.</summary>
    public int Meetings { get; set; }
    public double MeetingMinutes { get; set; }
    /// <summary>By nudge type ("stretch", "eyes", "lunch", ...).</summary>
    public Dictionary<string, NudgeTally> Nudges { get; set; } = new();
}

/// <summary>
/// A small day-by-day record of the things Vex otherwise forgets at midnight (coffees, meetings, how nudges were
/// answered), kept so the yearly Wrapped (<see cref="Wrapped"/>) has something to count. Started 2026-11-30, so
/// it only knows from then on; Wrapped says so rather than pretending. Local only: %LOCALAPPDATA%\Vex\tally.json.
/// The cumulative NudgeStats in state.json are left alone; they drive nudge timing, this is just history.
/// </summary>
public static class YearTally
{
    /// <summary>The whole file: when counting began, and one entry per day ("yyyy-MM-dd").</summary>
    public class Book
    {
        public DateTime Started { get; set; } = DateTime.Today;
        public Dictionary<string, DayTally> Days { get; set; } = new();
    }

    static readonly string FilePath = Path.Combine(Store.Dir, "tally.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    static readonly object gate = new();
    static Book? book;

    /// <summary>Loaded on first use; a missing or unreadable file starts a fresh book from today.</summary>
    static Book Data
    {
        get
        {
            if (book != null) return book;
            try { if (File.Exists(FilePath)) book = JsonSerializer.Deserialize<Book>(File.ReadAllText(FilePath)); }
            catch (Exception ex) { Store.Log($"Tally read: {ex.Message}"); }
            return book ??= new Book();
        }
    }

    static DayTally Day(DateTime day)
    {
        var key = day.ToString("yyyy-MM-dd");
        if (!Data.Days.TryGetValue(key, out var d)) Data.Days[key] = d = new DayTally();
        return d;
    }

    /// <summary>
    /// Every 15 s from the hub (and on quit): today's coffee count and meetings. Only written when something changed,
    /// so it's a few writes a day, not one every tick.
    /// </summary>
    public static void NoteToday(int coffees, IEnumerable<Meeting> meetings)
    {
        var real = meetings.Where(m => !m.AllDay && m.Response != "declined").ToList();
        double minutes = real.Sum(m => Math.Max(0, (m.End - m.Start).TotalMinutes));
        lock (gate)
        {
            var d = Day(DateTime.Today);
            if (d.Coffees == coffees && d.Meetings == real.Count && Math.Abs(d.MeetingMinutes - minutes) < 0.5) return;
            d.Coffees = coffees; d.Meetings = real.Count; d.MeetingMinutes = minutes;
            Save();
        }
    }

    /// <summary>A nudge of <paramref name="type"/> was answered: "done", "skipped" or "ignored".</summary>
    public static void Nudge(string type, string how)
    {
        lock (gate)
        {
            var d = Day(DateTime.Today);
            if (!d.Nudges.TryGetValue(type, out var n)) d.Nudges[type] = n = new NudgeTally();
            switch (how)
            {
                case "done": n.Done++; break;
                case "skipped": n.Skipped++; break;
                default: n.Ignored++; break;
            }
            Save();
        }
    }

    /// <summary>A copy of the days in <paramref name="year"/> up to and including <paramref name="until"/>, and when counting began.</summary>
    public static (DateTime Started, Dictionary<DateTime, DayTally> Days) Year(int year, DateTime until)
    {
        lock (gate)
        {
            var days = new Dictionary<DateTime, DayTally>();
            foreach (var (key, d) in Data.Days)
                if (DateTime.TryParseExact(key, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var day)
                    && day.Year == year && day <= until.Date)
                    days[day] = JsonSerializer.Deserialize<DayTally>(JsonSerializer.Serialize(d))!;   // a copy, so the caller can read it off the UI thread
            return (Data.Started, days);
        }
    }

    static void Save()
    {
        try
        {
            Directory.CreateDirectory(Store.Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(Data, Json));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch (Exception ex) { Store.Log($"Tally write: {ex.Message}"); }
    }
}

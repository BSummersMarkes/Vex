using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Vex;

/// <summary>Tweakable settings. Written out with defaults on first run; edit %LOCALAPPDATA%\Vex\config.json.</summary>
public class VexConfig
{
    public double MugDrainMinutes { get; set; } = 45;
    public double MugSteamMinutes { get; set; } = 15;
    /// <summary>Highest number offered in the mug menu's coffee-count dropdown (0 up to this, or today's count if higher).</summary>
    public int CoffeeMenuMax { get; set; } = 10;
    public double SleepAfterMinutes { get; set; } = 5;
    public double WalkSpeed { get; set; } = 70;          // DIP per second
    /// <summary>
    /// How often he re-reads the monitors' working areas (where the taskbar is) as a safety net, in seconds. Windows
    /// tells him about most changes straight away; this catches any it doesn't (VexFloor.cs).
    /// </summary>
    public double ScreenCheckSeconds { get; set; } = 2;
    /// <summary>
    /// How often he checks that he can still be clicked (window style, enabled, on top where he's drawn) and puts
    /// right whatever isn't, in seconds (VexClicks.cs).
    /// </summary>
    public double ClickCheckSeconds { get; set; } = 2;
    public string Model { get; set; } = "sonnet";
    public string? ClaudePath { get; set; }
    /// <summary>What Vex calls you. Asked on first run; defaults from the Windows account name.</summary>
    public string UserName { get; set; } = "";
    /// <summary>Optional, e.g. "Markes International". Only used to give Claude a bit of context.</summary>
    public string Workplace { get; set; } = "";
    /// <summary>"auto" (Lab Notebook if found, else the local folder), "notebook" or "local".</summary>
    public string NotesMode { get; set; } = "auto";
    /// <summary>Folder for local notes (markdown files). Default: Documents\Vex Notes.</summary>
    public string? NotesFolder { get; set; }
    /// <summary>Keep the app/window-title timeline on disk and share window titles with Claude when chatting.</summary>
    public bool ActivityLog { get; set; } = true;
    /// <summary>First-run setup has been completed.</summary>
    public bool SetupDone { get; set; }

    /// <summary>Chat panel and speech bubble: "dark", "light" or "system" (follow Windows). Tray → Theme.</summary>
    public string Theme { get; set; } = "dark";
    /// <summary>Hoodie colour as #RRGGBB; empty = the default deep teal ("Original" is #82292F, the first dark red). Tray → Theme.</summary>
    public string HoodieColour { get; set; } = "";
    /// <summary>Lightness shift on the hoodie colour, in HSL points (−10 darker to +15 lighter; 0 = as chosen). Setup → Theme.</summary>
    public double HoodieLightness { get; set; }
    /// <summary>Seasonal outfits: a Santa hat, bunny ears, an oni mask around their days (Occasions.All, VexOutfits.cs). Setup → Theme.</summary>
    public bool DressUp { get; set; } = true;
    /// <summary>How many days before an occasion its outfit goes on (it comes off after the day itself), unless the occasion sets its own.</summary>
    public int DressUpLeadDays { get; set; } = 5;
    /// <summary>
    /// For trying outfits on: an occasion id ("christmas", "easter", "halloween", or "birthday" for the party hat) is worn
    /// now whatever the date, even with DressUp off. Empty = go by the date. Setup → Theme → Try one on.
    /// </summary>
    public string DressUpPreview { get; set; } = "";

    // Your birthday (VexBirthday.cs). Setup → You; 0 = not set, so clearing the day or month turns it all off.
    /// <summary>Day of the month (1–31) and month (1–12) of your birthday. 29 Feb is kept on the 28th in other years.</summary>
    public int BirthdayDay { get; set; }
    public int BirthdayMonth { get; set; }
    /// <summary>Year you were born, optional (0 = not given). Only used for the odd line about your age.</summary>
    public int BirthdayYear { get; set; }
    /// <summary>
    /// Not about on the day (weekend, leave, Vex not running)? He still wishes you happy birthday the first time he sees
    /// you, up to this many days late. After that it's let go until next year.
    /// </summary>
    public int BirthdayLateDays { get; set; } = 21;
    /// <summary>How long the birthday party popper's confetti stays on screen, in seconds.</summary>
    public double ConfettiSeconds { get; set; } = 4.5;
    /// <summary>Bits of confetti in the burst (plus a streamer for every ten).</summary>
    public int ConfettiPieces { get; set; } = 80;

    /// <summary>Keep Vex (and his chat) out of screenshots and screen shares.</summary>
    public bool HideFromScreenCapture { get; set; } = true;

    // Presence and nudges (minutes unless noted).
    public double AwayMinutes { get; set; } = 10;           // idle this long (or locked 3+ min) is noted as time away; never a break
    public double NudgeGapMinutes { get; set; } = 15;       // at most one wellbeing nudge per gap
    public double EyesEveryMinutes { get; set; } = 20;
    public double StretchEveryMinutes { get; set; } = 55;
    /// <summary>Remote-session apps (process names) where a due stretch nudge waits until you switch to another window.</summary>
    public List<string> StretchHoldApps { get; set; } = new() { "TeamViewer", "mstsc" };
    /// <summary>Longest a stretch nudge is held back for those apps before it's shown anyway.</summary>
    public double StretchHoldMaxMinutes { get; set; } = 30;
    public double WaterEveryMinutes { get; set; } = 120;
    public double FocusCheckMinutes { get; set; } = 120;
    public string LunchBy { get; set; } = "13:30";
    /// <summary>When you go for lunch, Vex has his own (eats, then naps for the rest) on a timer. Setup → Behaviour.</summary>
    public bool LunchRoutine { get; set; } = true;
    /// <summary>How long that lunch timer runs, and the lunch break clock with it. Setup → Behaviour.</summary>
    public double LunchMinutes { get; set; } = 30;
    /// <summary>A countdown clock beside Vex during a timed break: the eyes look-away and lunch. Setup → Behaviour.</summary>
    public bool BreakClock { get; set; } = true;
    /// <summary>How long the look-away from the eyes nudge's "Looking away" lasts (the 20 of 20-20-20).</summary>
    public double EyeBreakSeconds { get; set; } = 20;
    /// <summary>He eats for a random time between these (never more than half the break), then naps.</summary>
    public double LunchEatMinMinutes { get; set; } = 5;
    public double LunchEatMaxMinutes { get; set; } = 10;
    /// <summary>Idle this long (or locked) during his lunch means you've gone; your next input then wakes him early.</summary>
    public double LunchAwayMinutes { get; set; } = 3;
    /// <summary>
    /// After a good night in chat ([[sleep: night]], VexNight.cs) he sleeps until your first keyboard or mouse input
    /// after this time ("HH:mm") the next morning.
    /// </summary>
    public string NightWakeTime { get; set; } = "07:00";
    public string EndOfDay { get; set; } = "17:15";
    public int[] MeetingWarnMinutes { get; set; } = { 10, 2 };

    /// <summary>Morning brief on the first sight of you each day: meetings, to-dos, what carried over.</summary>
    public bool MorningBrief { get; set; } = true;
    /// <summary>Global hotkey that opens the chat from anywhere (e.g. "Ctrl+Alt+V"). Empty = none.</summary>
    public string QuickChatHotkey { get; set; } = "Ctrl+Alt+V";
    /// <summary>Close the chat when you click somewhere else (unless he's replying or there's a half-written message).</summary>
    public bool ChatClosesOnClickAway { get; set; } = true;
    /// <summary>How long an unanswered nudge or card waits in the chat's Pending tab before it's cleared.</summary>
    public double PendingKeepDays { get; set; } = 7;
    /// <summary>How many pictures can be pasted into one chat message.</summary>
    public int ChatImagesPerMessage { get; set; } = 3;
    /// <summary>Pasted pictures bigger than this (pixels, longest side) are scaled down before they're sent to Claude.</summary>
    public int ChatImageMaxSide { get; set; } = 1568;
    /// <summary>
    /// Timers and reminders typed in the chat ("timer 10m", "remind me at 3pm to call Sam") are set at once, locally,
    /// without asking Claude (Services.QuickReminders). Off: every message goes to Claude as before.
    /// </summary>
    public bool ChatLocalReminders { get; set; } = true;

    // Idle activities (VexActs.cs).
    /// <summary>
    /// Which idle activities he may pick when he's bored, by id (see IdleActs.All). Missing ids use that activity's
    /// default (on). All off: he just stands about. Setup → Behaviour → Idle activities.
    /// </summary>
    public Dictionary<string, bool> IdleActivities { get; set; } = new();
    /// <summary>Roughly how long one juggling session lasts, in seconds (not counting putting the mug down and picking it up).</summary>
    public double JuggleSeconds { get; set; } = 6;
    /// <summary>Chance (0–1) that he drops a ball mid-juggle, looks unimpressed and picks it up.</summary>
    public double JuggleDropChance { get; set; } = 0.15;
    /// <summary>Shortest window edge (screen pixels, the part on screen) he'll climb up or down.</summary>
    public double ClimbMinEdgePixels { get; set; } = 80;
    /// <summary>How fast he climbs, DIP per second (walking is WalkSpeed).</summary>
    public double ClimbSpeed { get; set; } = 55;
    /// <summary>Roughly how long a jet pack flight lasts, in seconds (not counting strapping it on and putting it away).</summary>
    public double JetpackSeconds { get; set; } = 6;
    /// <summary>Chance (0–1) that a jet pack flight includes a loop-the-loop.</summary>
    public double JetpackLoopChance { get; set; } = 0.5;
    /// <summary>Furthest he flies to either side of where he took off, in DIP (always kept on his monitor and clear of the window you're in).</summary>
    public double JetpackRange { get; set; } = 450;
    /// <summary>Highest he flies above the taskbar, in DIP (lower if the window you're in is above him).</summary>
    public double JetpackMaxHeight { get; set; } = 320;

    // Falling (VexParachute.cs).
    /// <summary>A small parachute on long falls (being dropped, or dropping off a window top). Off: he just falls, as before.</summary>
    public bool Parachute { get; set; } = true;
    /// <summary>Falls shorter than this (DIP, from where he starts to the taskbar) skip the parachute.</summary>
    public double ParachuteMinDrop { get; set; } = 300;
    /// <summary>How far (DIP) he falls before the parachute pops open.</summary>
    public double ParachuteOpenAfter { get; set; } = 90;
    /// <summary>How fast he drifts down under the parachute, DIP per second.</summary>
    public double ParachuteSpeed { get; set; } = 85;
    /// <summary>How far he sways under the parachute, in degrees either way.</summary>
    public double ParachuteSway { get; set; } = 9;

    // Showing off on request ([[show: …]] in chat; VexSkills.cs).
    /// <summary>
    /// Something asked for that needs the chat out of the way (his daemon, climbing, a nap…) waits for it to close;
    /// if it hasn't had its chance after this many seconds, it's quietly dropped rather than turning up out of nowhere.
    /// </summary>
    public double ShowWaitSeconds { get; set; } = 180;
    /// <summary>How long a nap or a stint at the laptop lasts when it's only being shown, in seconds.</summary>
    public double ShowSeconds { get; set; } = 20;

    // His daemon (VexDaemon.cs).
    /// <summary>
    /// His daemon: a little cat (that sometimes shapeshifts) who now and then comes out of his hoodie to play when he's
    /// bored and you're at the desk. Setup → Behaviour.
    /// </summary>
    public bool Daemon { get; set; } = true;
    /// <summary>"rare", "sometimes" or "often": which of the DaemonXxxMinutes below sets how often it comes out. Setup → Behaviour.</summary>
    public string DaemonFrequency { get; set; } = "sometimes";
    /// <summary>Average minutes between its visits (counted while Vex runs) for each frequency; never less than the cooldown.</summary>
    public double DaemonRareMinutes { get; set; } = 120;
    public double DaemonSometimesMinutes { get; set; } = 60;
    public double DaemonOftenMinutes { get; set; } = 25;
    /// <summary>It never comes out again sooner than this many minutes after its last visit, whatever the frequency.</summary>
    public double DaemonCooldownMinutes { get; set; } = 20;
    /// <summary>Chance (0–1) that it shapeshifts during a visit (into a mouse, moth or bird, or all three in turn).</summary>
    public double DaemonShiftChance { get; set; } = 0.4;

    // Coding at the laptop (VexCoding.cs).
    /// <summary>While his workshop is building, he sits in a corner and types on a laptop. Setup → Behaviour.</summary>
    public bool CodingAtLaptop { get; set; } = true;
    /// <summary>Also sit at the laptop while one of your Claude Code sessions is working (needs the Claude Code hooks).</summary>
    public bool CodingForClaude { get; set; } = false;
    /// <summary>"right" or "left": the bottom corner of his screen he works in.</summary>
    public string CodingCorner { get; set; } = "right";
    /// <summary>A Claude Code turn has to run this long (seconds) before he fetches the laptop, so quick answers don't send him off.</summary>
    public double CodingClaudeAfterSeconds { get; set; } = 20;
    /// <summary>A session still "working" after this many minutes is assumed stuck (its Stop hook never came), so he packs up.</summary>
    public double CodingClaudeMaxMinutes { get; set; } = 120;

    // Memory and the daily diary.
    /// <summary>
    /// Vex's own pages (markdown), the one copy both he and the Lab Notebook use. Null = not chosen yet: on start he
    /// picks the default outside AppData (Memory.DefaultFolder), moves the pages there and writes it here. Setup → Privacy.
    /// </summary>
    public string? MemoryFolder { get; set; }
    /// <summary>Writes each day's diary entry (and files what he learned) from the chat and activity, the next morning.</summary>
    public string DiaryModel { get; set; } = "sonnet";

    // Watching: curiosity about what you work on, and (allowlisted apps only) reading the window in front.
    /// <summary>Now and then, asks you about something he keeps seeing in window titles and doesn't know yet.</summary>
    public bool Curious { get; set; } = true;
    public double CuriousEveryMinutes { get; set; } = 90;
    public int CuriousPerDay { get; set; } = 3;
    /// <summary>
    /// Apps (process names, e.g. "WINWORD", "EXCEL", "Code") whose window text Vex may read when they're in front:
    /// sent with chat messages and used for his questions. Empty = never. Exclusions and password fields still apply.
    /// </summary>
    public List<string> WatchContentApps { get; set; } = new();
    public int WatchContentChars { get; set; } = 3000;

    // Going home: a pack-up nudge with a traffic check.
    /// <summary>When you leave work (HH:mm). Empty = no pack-up nudge.</summary>
    public string LeaveAt { get; set; } = "";
    /// <summary>
    /// Days that leave at a different time from LeaveAt, by short day name ("Fri": "16:15"). Empty or missing = LeaveAt.
    /// Only used while LeaveAt is set, so clearing that still turns the pack-up nudge off. Setup → Going home.
    /// </summary>
    public Dictionary<string, string> LeaveAtByDay { get; set; } = new() { ["Fri"] = "16:15" };
    public double PackUpMinutes { get; set; } = 15;
    public List<string> CommuteDays { get; set; } = new() { "Mon", "Tue", "Wed", "Thu", "Fri" };
    /// <summary>"drive", "transit" (train or bus), "cycle" or "walk": the map's travel mode. Live traffic is only for "drive".</summary>
    public string CommuteBy { get; set; } = "drive";
    /// <summary>Addresses or postcodes. Sent to TomTom (if a key is set) to find the route; otherwise used for a Google Maps link.</summary>
    public string WorkAddress { get; set; } = "";
    public string HomeAddress { get; set; } = "";
    /// <summary>Free key from developer.tomtom.com. Empty = no live traffic, just a "Check traffic" maps link.</summary>
    public string TomTomKey { get; set; } = "";
    /// <summary>Country code(s) for looking up the addresses (bare postcodes can match abroad otherwise).</summary>
    public string TrafficCountry { get; set; } = "GB";
    /// <summary>Delay (minutes over the usual) at which he suggests leaving early.</summary>
    public double TrafficSlowMinutes { get; set; } = 10;

#if !LITE
    // Home days: where you're working is worked out from the network (Services/Whereabouts.cs), on this PC only.
    /// <summary>On a home day, nudge to clock in when you first sit down and to clock out at ClockOutAt. Setup → Home days.</summary>
    public bool ClockNudges { get; set; } = true;
    /// <summary>When to clock out on a home day (HH:mm). Empty = LeaveAt. Replaces the pack-up nudge on home days.</summary>
    public string ClockOutAt { get; set; } = "";
    /// <summary>An unanswered clock-in nudge comes back after this long, at most ClockInMaxNudges times a day.</summary>
    public double ClockInRepeatMinutes { get; set; } = 10;
    public int ClockInMaxNudges { get; set; } = 3;
    /// <summary>How long "Snooze" puts the clock-in or clock-out nudge off.</summary>
    public double ClockSnoozeMinutes { get; set; } = 10;
    /// <summary>Networks saved with "This network is home" / "…is the office" in Setup. Several per place is fine.</summary>
    public List<NetPrint> HomeNetworks { get; set; } = new();
    public List<NetPrint> OfficeNetworks { get; set; } = new();
    /// <summary>Words in an adapter's name or description that mark it as a VPN (dial-up/PPP adapters always count).</summary>
    public List<string> VpnAdapterWords { get; set; } = new()
    {
        "VPN", "Virtual Private", "AnyConnect", "GlobalProtect", "PANGP", "Fortinet", "FortiClient", "WireGuard", "Wintun",
        "TAP-Windows", "OpenVPN", "Juniper", "Pulse Secure", "Ivanti", "Zscaler", "SonicWall", "Check Point", "NordLynx",
    };
#endif

    // Integrations.
    public int HookPort { get; set; } = 47321;
    public string? CalendarJsonPath { get; set; }           // Power Automate export; default %OneDriveCommercial%\Vex\calendar.json
    /// <summary>
    /// How many working days past today the calendar reads ahead, for "what's on tomorrow?" (1 = the next working day,
    /// so Monday on a Friday). 0 = today only. Nudges and warnings only ever use today's.
    /// </summary>
    public int CalendarDaysAhead { get; set; } = 1;
    /// <summary>
    /// Read each meeting's organiser, attendees, your response and the start of the invite text, not just its title,
    /// time and place. Turn off if classic Outlook ever asks whether to allow a program to read email addresses.
    /// </summary>
    public bool CalendarDetails { get; set; } = true;
    public double ClaudeRenudgeMinutes { get; set; } = 5;
    /// <summary>
    /// Copy open journal to-dos onto the Lab Notebook's To-Do list and keep ticks in step both ways (via its inbox).
    /// Off = the To-Do list is left alone, as before.
    /// </summary>
    public bool TodoListMirror { get; set; } = true;
    /// <summary>A soft knock sound when Vex knocks on the screen for a nudge (never during calls).</summary>
    public bool KnockSound { get; set; } = true;
    public bool DebugEndpoints { get; set; } = false;

    // Workshop: Vex changing his own code through Claude Code when asked in chat. Setup → Self-editing.
    /// <summary>
    /// The switch for the workshop: he may change his own code, and only inside <see cref="SourcePath"/>. Null (a new
    /// install, or config.json from before this setting) = on only if SourcePath is already set, as it used to be, so
    /// it's off unless someone chose a folder. Setup writes true or false.
    /// </summary>
    public bool? SelfEdit { get; set; }
    /// <summary>Vex's source repo (the folder with build.ps1): the one folder the workshop may touch. Null = none chosen.</summary>
    public string? SourcePath { get; set; }
    public string WorkshopModel { get; set; } = "opus";         // writes the code
    public string WorkshopReviewModel { get; set; } = "opus";   // checks it before commit
    /// <summary>Push to origin after an approved commit.</summary>
    public bool WorkshopPush { get; set; } = true;
    public double WorkshopTimeoutMinutes { get; set; } = 45;

#if !LITE
    // Vex Wrapped: a year-in-review once a year (Services/Wrapped.cs).
    /// <summary>Put together and offer the yearly Wrapped. Off: it never comes by itself (Setup's preview still works).</summary>
    public bool Wrapped { get; set; } = true;
    /// <summary>The day it's made each year (20 December by default); offered the first time you're at the desk on or after it.</summary>
    public int WrappedMonth { get; set; } = 12;
    public int WrappedDay { get; set; } = 20;
    /// <summary>Away from that day on (Christmas, leave)? It's still offered up to this many days later, then let go until next year.</summary>
    public int WrappedLateDays { get; set; } = 21;
    /// <summary>
    /// Have Claude write the remarks, projects and closing line (one background call, like the diary's). Off: the
    /// numbers are the same and the lines are his own canned ones, and nothing about it leaves the PC.
    /// </summary>
    public bool WrappedUseClaude { get; set; } = true;
#endif
    /// <summary>Full-screen apps that are just work (remote desktops, VMs): don't hide or go quiet for these.</summary>
    public List<string> FullScreenIsWork { get; set; } = new() { "mstsc", "msrdc", "vmconnect", "CDViewer", "wfica32", "vmware", "VirtualBoxVM" };

#if !LITE
    // Staying up (Services/Lifeline.cs): a crash log, a clean-exit marker and a watchdog that restarts him.
    /// <summary>Restart Vex if he exits without Quit (a crash, Task Manager). Takes effect from the next start.</summary>
    public bool Watchdog { get; set; } = true;
    /// <summary>Wait before the watchdog's first restart; it doubles for each further restart within WatchdogWindowMinutes.</summary>
    public double WatchdogDelaySeconds { get; set; } = 10;
    /// <summary>The watchdog gives up after this many restarts within WatchdogWindowMinutes, so a crash loop can't spin.</summary>
    public int WatchdogMaxRestarts { get; set; } = 3;
    public double WatchdogWindowMinutes { get; set; } = 30;
    /// <summary>More UI errors than this in a minute means something's stuck failing every frame: exit so the watchdog restarts him.</summary>
    public int UiErrorsPerMinute { get; set; } = 30;
    /// <summary>crash.log starts afresh past this size; the last CrashLogKeep files are kept as crash.1.log, crash.2.log, ...</summary>
    public int CrashLogKB { get; set; } = 256;
    public int CrashLogKeep { get; set; } = 3;
    /// <summary>How often a memory and handle count goes into vex.log, to spot slow leaks over a long run. 0 = never.</summary>
    public double HealthLogMinutes { get; set; } = 60;
#endif

    // Privacy: never recorded, never sent anywhere. Matched case-insensitively.
    public List<string> ExcludedApps { get; set; } = new()
    {
        "KeePass", "KeePassXC", "Bitwarden", "1Password", "LastPass", "Dashlane", "NordPass",
        "CredentialUIBroker", "LogonUI", "consent",
    };
    public List<string> ExcludedTitleWords { get; set; } = new()
    {
        "password", "passcode", "sign in", "sign-in", "log in", "login", "credential", "authenticator",
        "one-time", "2fa", "bank", "payroll", "inprivate", "incognito", "private browsing",
    };
}

public class NudgeStat
{
    public int Acted { get; set; }
    public int Dismissed { get; set; }
    public int Ignored { get; set; }
    /// <summary>Multiplies the nudge's interval: drifts up when brushed off, back down when acted on.</summary>
    public double Factor { get; set; } = 1;
}

public class Reminder
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    /// <summary>When it's next due. A repeating one moves on to its next day after it's shown.</summary>
    public DateTime At { get; set; }
    public string Text { get; set; } = "";
    /// <summary>"" once, else "daily", "weekdays", "weekends" or days like "Mon,Thu" (Services.ReminderTimes).</summary>
    public string Repeat { get; set; } = "";
}

#if !LITE
/// <summary>
/// A network as seen from this PC, saved in Setup → Home days as home or the office (Services/Whereabouts.cs). Lists,
/// because a PC can be on wired and Wi-Fi at once. Read locally only; nothing here is ever sent anywhere.
/// </summary>
public class NetPrint
{
    /// <summary>Connected Wi-Fi network names (SSIDs). Empty when wired, or if Windows won't say (location access off).</summary>
    public List<string> WiFi { get; set; } = new();
    /// <summary>The default gateways' (routers') MAC addresses, from Windows' ARP cache.</summary>
    public List<string> Gateways { get; set; } = new();
    /// <summary>Connection-specific DNS suffixes handed out on the non-VPN adapters (e.g. "markes.local").</summary>
    public List<string> DnsSuffixes { get; set; } = new();
    /// <summary>One of those suffixes is the domain this PC is joined to.</summary>
    public bool DomainNetwork { get; set; }
    /// <summary>A VPN adapter was up.</summary>
    public bool Vpn { get; set; }
    public DateTime Saved { get; set; }
}
#endif

/// <summary>Day-to-day state that survives restarts.</summary>
public class VexState
{
    public string Date { get; set; } = "";
    public int Coffees { get; set; }
    public DateTime RefilledAt { get; set; } = DateTime.MinValue;
    /// <summary>
    /// For each of today's refills (newest last), when the mug had been filled before it, so "Undo last refill" on the
    /// mug's menu can put the level back as it was. Cleared with the count each day.
    /// </summary>
    public List<DateTime> RefillUndo { get; set; } = new();
    public string? ChatSessionId { get; set; }
    /// <summary>Fingerprint of the system prompt the chat session started with; a change starts a new session.</summary>
    public string? ChatPersonaHash { get; set; }
    public Dictionary<string, NudgeStat> NudgeStats { get; set; } = new();
    public List<Reminder> Reminders { get; set; } = new();
    /// <summary>Once-a-day nudges already given today (type names).</summary>
    public List<string> DoneToday { get; set; } = new();
    /// <summary>The last break or lunch you confirmed (nudge button or chat), and which: "break" or "lunch". Never guessed.</summary>
    public DateTime LastBreakAt { get; set; } = DateTime.MinValue;
    public string LastBreakKind { get; set; } = "";
    /// <summary>Old memory files/pages have been gathered into the memory folder (Services/Memory.cs), once.</summary>
    public bool MemoryAdopted { get; set; }
    /// <summary>The day the chat session started; a new day starts a new session (yesterday's is in the diary).</summary>
    public string? ChatSessionDate { get; set; }
    /// <summary>Questions Vex has asked by himself (newest last), so he doesn't ask the same thing twice.</summary>
    public List<string> AskedQuestions { get; set; } = new();
    public int AskedToday { get; set; }
    /// <summary>Address → "lat,lon|type/entityType" from TomTom, so addresses are looked up once.</summary>
    public Dictionary<string, string> GeoCache { get; set; } = new();
    /// <summary>Nudges and Build it / Restart cards that went unanswered, for the chat's Pending tab (Services/Pending.cs).</summary>
    public List<Services.PendingItem> Pending { get; set; } = new();
    /// <summary>"home" or "office" when you've said where you are today (menu or chat), overriding detection; "" = detect. Cleared daily.</summary>
    public string WhereOverride { get; set; } = "";
    /// <summary>Clock-in nudges shown today (capped by ClockInMaxNudges).</summary>
    public int ClockInNudges { get; set; }
    /// <summary>Outfits he's already remarked on, as "id-year" (e.g. "halloween-2026"), so it's one comment a year each.</summary>
    public List<string> DressUpRemarked { get; set; } = new();
    /// <summary>The year of the last birthday he's wished you happy birthday for, so it's once a year (VexBirthday.cs).</summary>
    public int BirthdayGreetedYear { get; set; }
    /// <summary>The day ("yyyy-MM-dd") that greeting was given: he keeps the party hat on for the rest of it, late or not.</summary>
    public string BirthdayGreetedOn { get; set; } = "";
    /// <summary>
    /// Asleep for the night after a good night in chat (VexNight.cs): the morning wake time it runs to, null when not.
    /// Kept here, not in memory, so a restart overnight doesn't wake him. Not cleared at midnight: the night spans it.
    /// </summary>
    public DateTime? NightUntil { get; set; }
    /// <summary>The last year whose Wrapped has been offered (Services/Wrapped.cs), so it's once a year. Previews don't count.</summary>
    public int WrappedShownYear { get; set; }
    /// <summary>Journal checkboxes paired with items on the Lab Notebook's To-Do list (Services/Notebook.cs, TodoListMirror).</summary>
#if !LITE
    public List<Services.TodoLink> TodoLinks { get; set; } = new();
#endif
}

static class Store
{
    /// <summary>%LOCALAPPDATA%\Vex, or VEX_DATA_DIR if set (testing a fresh install side by side).</summary>
    public static readonly string Dir = Environment.GetEnvironmentVariable("VEX_DATA_DIR") is { Length: > 0 } d ? d : DefaultDir;
#if LITE
    public static string DefaultDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vex Lite");
#else
    public static string DefaultDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vex");
#endif
    static readonly string ConfigPath = Path.Combine(Dir, "config.json");
    static readonly string StatePath = Path.Combine(Dir, "state.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static VexConfig Config { get; } = Load<VexConfig>(ConfigPath, writeDefaults: true);

    /// <summary>Rewrites config.json so settings added in newer versions show up for editing.</summary>
    public static void SaveConfig() => Write(ConfigPath, Config);
    public static VexState State { get; } = Load<VexState>(StatePath, writeDefaults: false);

    public static string Today => DateTime.Now.ToString("yyyy-MM-dd");

    /// <summary>Resets daily counters when the date changes.</summary>
    public static void RollDay()
    {
        if (State.Date == Today) return;
        State.Date = Today;
        State.Coffees = 0;
        State.RefillUndo.Clear();
        State.DoneToday.Clear();
        State.AskedToday = 0;
        State.WhereOverride = "";   // "home today" means today
        State.ClockInNudges = 0;
        SaveState();
    }

    public static void SaveState() => Write(StatePath, State);

    public static void Log(string what)
    {
        try { File.AppendAllText(Path.Combine(Dir, "vex.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {what}{Environment.NewLine}"); }
        catch { }
    }

    static T Load<T>(string path, bool writeDefaults) where T : new()
    {
        try
        {
            if (File.Exists(path)) return JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? new T();
        }
        catch (Exception ex) { Log($"Couldn't read {path}: {ex.Message}"); }
        var fresh = new T();
        if (writeDefaults) Write(path, fresh);
        return fresh;
    }

    static void Write<T>(string path, T value)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(value, Json));
#if LITE
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
#else
            File.Move(tmp, path, overwrite: true);
#endif
        }
        catch (Exception ex) { Log($"Couldn't write {path}: {ex.Message}"); }
    }
}

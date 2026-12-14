using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows;
using Forms = System.Windows.Forms;

namespace Vex;

public partial class App : Application
{
    Mutex? single;
    Forms.NotifyIcon? tray;
    VexWindow? vex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
#if !LITE
        // Started as Vex's watchdog (Services/Lifeline.cs): no windows, just wait for him and restart him if he dies.
        if (e.Args.Length == 2 && e.Args[0] == "--watchdog" && int.TryParse(e.Args[1], out var watched))
        {
            Services.Lifeline.Watch(watched);
            Shutdown();
            return;
        }
#endif
        single = new Mutex(true, MutexName, out bool first);
        if (!first)
        {
            Store.Log("A second copy of Vex started and left again: one is already running.");
            Shutdown(); return;
        }

#if LITE
        DispatcherUnhandledException += (_, ex) => { Store.Log($"Unhandled: {ex.Exception}"); ex.Handled = true; };
#else
        // Every unhandled error goes into crash.log (UI thread, background threads, tasks, the tray menu).
        Services.Lifeline.Install(this);
#endif

        // First run: a few questions, so nothing personal is baked into the exe.
        if (!Store.Config.SetupDone && new SetupWindow().ShowDialog() != true) { Shutdown(); return; }
#if !LITE
        // How did the last run end? Then mark this one as running and start its watchdog.
        Services.Lifeline.Begin(restarted: e.Args.Contains("--restarted"));
#endif

        KeepLaunchersCurrent();

        vex = new VexWindow();
        vex.Show();

        // Just the essentials, same as right-clicking Vex. Everything else lives in Setup
        // (Behaviour → Right now, Privacy → Your data).
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Setup…", null, (_, _) => OpenSetup());
        menu.Items.Add("What Vex knows…", null, (_, _) => ShowStatus());
#if !LITE
        menu.Items.Add(WhereMenu(menu));
#endif
        menu.Items.Add(ThemeMenu(menu));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => Quit());
        tray = new Forms.NotifyIcon { Icon = MakeIcon(), Text = "Vex", Visible = true, ContextMenuStrip = menu };
        tray.MouseClick += (_, me) => { if (me.Button == Forms.MouseButtons.Left) vex.OpenChat(); };
    }

    /// <summary>
    /// One Vex per data folder: a test copy with its own VEX_DATA_DIR can run beside the real one. The watchdog also
    /// checks it, so it never starts a second Vex beside one that's already back.
    /// </summary>
    internal static string MutexName
    {
        get
        {
            var instance = Store.Dir == Store.DefaultDir ? "" : "." + Store.Dir.ToLowerInvariant().Replace('\\', '/');   // no backslashes in a mutex name
#if LITE
            return @"Local\Vex.Lite" + instance;   // can run beside the full Vex
#else
            return @"Local\Vex.Companion" + instance;
#endif
        }
    }

    /// <summary>Tray or right-click → Setup…: the settings window, with Vex's "Right now" actions in it.</summary>
    public void OpenSetup()
    {
        if (vex == null) return;
        if (new SetupWindow(vex).ShowDialog() == true) { Services.Hub.ApplySettings(); vex.Say("Settings saved.", 3, important: true); }
    }

    /// <summary>Tray or right-click → What Vex knows…: a line per source (sitting, notes, calendar, Claude Code, quiet mode) in a bubble.</summary>
    public void ShowStatus() => vex?.Say(Status(), 20, important: true);

    /// <summary>The theme choices, shared by the tray's and Vex's own Theme menus.</summary>
    static readonly (string Name, string Value)[] Themes = { ("Dark", "dark"), ("Light", "light"), ("Match Windows", "system") };

    /// <summary>
    /// Tray → Theme: dark/light/follow Windows for the chat and bubbles, and the hoodie colour. The hoodie's
    /// lightness is a slider in Setup → Theme, so this stays a short list.
    /// </summary>
    static Forms.ToolStripMenuItem ThemeMenu(Forms.ContextMenuStrip menu)
    {
        var root = new Forms.ToolStripMenuItem("Theme");
        var themes = Themes
            .Select(t => new Forms.ToolStripMenuItem(t.Item1, null, (_, _) => Theme.SetTheme(t.Item2)) { Tag = t.Item2 }).ToList();
        root.DropDownItems.AddRange(themes.ToArray());
        root.DropDownItems.Add(new Forms.ToolStripSeparator());

        var hoodie = new Forms.ToolStripMenuItem("Hoodie colour");
        foreach (var (name, hex) in Theme.Hoodies)
        {
            var c = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
            hoodie.DropDownItems.Add(new Forms.ToolStripMenuItem(name, Swatch(c), (_, _) => Theme.SetHoodie(c)) { Tag = hex });
        }
        hoodie.DropDownItems.Add(new Forms.ToolStripSeparator());
        hoodie.DropDownItems.Add("Custom…", null, (_, _) => PickCustomHoodie());
        root.DropDownItems.Add(hoodie);

        // Tick the current choices each time the menu opens.
        menu.Opening += (_, _) =>
        {
            foreach (var t in themes) t.Checked = (string)t.Tag! == Store.Config.Theme;
            var current = Theme.Hex(Theme.HoodieChoice);   // the preset as picked, whatever the lightness slider says
            foreach (var item in hoodie.DropDownItems.OfType<Forms.ToolStripMenuItem>())
                item.Checked = item.Tag is string hex && string.Equals(hex, current, StringComparison.OrdinalIgnoreCase);
        };
        return root;
    }

    /// <summary>
    /// Right-click Vex → Theme: the same choices as the tray's, as a WPF menu (his own menu isn't a WinForms one).
    /// Built fresh each time his menu opens, so the ticks are always current.
    /// </summary>
    internal static System.Windows.Controls.MenuItem ThemeMenu()
    {
        static System.Windows.Controls.MenuItem Item(string header, bool ticked, Action a)
        {
            var mi = new System.Windows.Controls.MenuItem { Header = header, IsChecked = ticked };
            mi.Click += (_, _) => a();
            return mi;
        }
        var root = new System.Windows.Controls.MenuItem { Header = "Theme" };
        foreach (var (name, value) in Themes) root.Items.Add(Item(name, value == Store.Config.Theme, () => Theme.SetTheme(value)));
        root.Items.Add(new System.Windows.Controls.Separator());

        var hoodie = new System.Windows.Controls.MenuItem { Header = "Hoodie colour" };
        var current = Theme.Hex(Theme.HoodieChoice);
        foreach (var (name, hex) in Theme.Hoodies)
        {
            var c = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(hex);
            var mi = Item(name, string.Equals(hex, current, StringComparison.OrdinalIgnoreCase), () => Theme.SetHoodie(c));
            mi.Icon = new System.Windows.Shapes.Rectangle { Width = 14, Height = 14, Fill = Theme.Brush(c) };
            hoodie.Items.Add(mi);
        }
        hoodie.Items.Add(new System.Windows.Controls.Separator());
        hoodie.Items.Add(Item("Custom…", false, PickCustomHoodie));
        root.Items.Add(hoodie);
        return root;
    }

#if !LITE
    /// <summary>
    /// The choices on the Where today menu: say where you are for today (when the network guess is wrong or unsure),
    /// or go back to the guess. Null = detect. Shared by the tray's and Vex's own menus.
    /// </summary>
    static readonly (string Name, Services.Place? Place)[] Wheres =
    {
        ("I'm working from home today", Services.Place.Home), ("I'm at the office today", Services.Place.Office), ("Work it out from the network", null),
    };

    /// <summary>Header showing today's place, so the menu doubles as a glance at what he thinks.</summary>
    static string WhereHeader() => $"Where today: {Services.Whereabouts.Describe(Services.Hub.Where.Today)}";

    static void SetWhere(Services.Place? place) =>
        Services.Hub.Vex.Say(Services.Hub.Where.SetOverride(place, "menu"), 4, important: true);

    /// <summary>Tray → Where today, ticked and relabelled each time the menu opens.</summary>
    static Forms.ToolStripMenuItem WhereMenu(Forms.ContextMenuStrip menu)
    {
        var root = new Forms.ToolStripMenuItem(WhereHeader());
        var items = Wheres.Select(w => new Forms.ToolStripMenuItem(w.Name, null, (_, _) => SetWhere(w.Place)) { Tag = w.Place }).ToList();
        root.DropDownItems.AddRange(items.Take(2).ToArray());
        root.DropDownItems.Add(new Forms.ToolStripSeparator());
        root.DropDownItems.Add(items[2]);
        menu.Opening += (_, _) =>
        {
            root.Text = WhereHeader();
            foreach (var i in items) i.Checked = (Services.Place?)i.Tag == Services.Hub.Where.Override;
        };
        return root;
    }

    /// <summary>Right-click Vex → Where today: the same choices as the tray's, as a WPF menu, built fresh each time.</summary>
    internal static System.Windows.Controls.MenuItem WhereMenu()
    {
        var root = new System.Windows.Controls.MenuItem { Header = WhereHeader() };
        foreach (var (name, place) in Wheres)
        {
            if (place == null) root.Items.Add(new System.Windows.Controls.Separator());
            var mi = new System.Windows.Controls.MenuItem { Header = name, IsChecked = place == Services.Hub.Where.Override };
            mi.Click += (_, _) => SetWhere(place);
            root.Items.Add(mi);
        }
        return root;
    }
#endif

    /// <summary>Theme → Hoodie colour → Custom…: the Windows colour picker, starting from the current colour.</summary>
    static void PickCustomHoodie()
    {
        var cur = Theme.HoodieChoice;
        using var dlg = new Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(cur.R, cur.G, cur.B) };
        if (dlg.ShowDialog() == Forms.DialogResult.OK)
            Theme.SetHoodie(System.Windows.Media.Color.FromRgb(dlg.Color.R, dlg.Color.G, dlg.Color.B));
    }

    /// <summary>A little colour square for the hoodie menu.</summary>
    static Bitmap Swatch(System.Windows.Media.Color c)
    {
        var bmp = new Bitmap(16, 16);
        using var g = Graphics.FromImage(bmp);
        using var b = new SolidBrush(System.Drawing.Color.FromArgb(c.R, c.G, c.B));
        g.FillRectangle(b, 1, 1, 14, 14);
        return bmp;
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
#if LITE
    const string RunName = "Vex Lite";
#else
    const string RunName = "Vex";
#endif

    internal static bool StartsWithWindows()
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey);
        return k?.GetValue(RunName) is string;
    }

    /// <summary>Per-user startup entry (no admin needed). Points at whichever Vex.exe is running.</summary>
    internal static void SetStartup(bool on)
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) k.SetValue(RunName, $"\"{Native.ExePath}\"");
        else k.DeleteValue(RunName, throwOnMissingValue: false);
    }

    /// <summary>
    /// Each start: if the startup entry is on but names another Vex.exe (the folder was moved or renamed, so Windows
    /// quietly skips it), point it here; and keep a Start menu shortcut to this exe so he can be found and started
    /// by hand. Only for the real Vex, not a test copy with its own VEX_DATA_DIR.
    /// </summary>
    static void KeepLaunchersCurrent()
    {
        if (Store.Dir != Store.DefaultDir) return;
        var exe = Native.ExePath;
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (k?.GetValue(RunName) is string cur && !string.Equals(cur.Trim().Trim('"'), exe, StringComparison.OrdinalIgnoreCase))
            {
                k.SetValue(RunName, $"\"{exe}\"");
                Store.Log($"Startup entry pointed at {cur}; now points at \"{exe}\".");
            }
        }
        catch (Exception ex) { Store.Log($"Startup entry check failed: {ex.Message}"); }

        try
        {
            var lnk = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), RunName + ".lnk");
            // WScript.Shell through late binding, so it builds the same for Vex (net10) and Vex Lite (net48).
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType)!;
            try
            {
                object sc = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnk })!;
                var t = sc.GetType();
                var target = t.InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, sc, null) as string;
                var icon = t.InvokeMember("IconLocation", System.Reflection.BindingFlags.GetProperty, null, sc, null) as string;
                var wantIcon = exe + ",0";   // his head, built into the exe (vex.ico)
                if (System.IO.File.Exists(lnk) && string.Equals(target, exe, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(icon, wantIcon, StringComparison.OrdinalIgnoreCase)) return;
                t.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { exe });
                t.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { wantIcon });
                t.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { System.IO.Path.GetDirectoryName(exe)! });
                t.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, sc, new object[] { "Start " + RunName });
                t.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, null);
                Store.Log($"Start menu shortcut {(string.IsNullOrEmpty(target) ? "made for" : string.Equals(target, exe, StringComparison.OrdinalIgnoreCase) ? "updated for" : $"moved from {target} to")} {exe}.");
            }
            finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
        }
        catch (Exception ex) { Store.Log($"Start menu shortcut failed: {ex.Message}"); }
    }

    /// <summary>Opens a file or folder in its usual app. Setup → Privacy → Your data uses it.</summary>
    internal static void Open(string path) =>
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });

    static string Status()
    {
#if LITE
        var cal = Services.Hub.Calendar;
        var next = Store.State.Reminders.OrderBy(r => r.At).FirstOrDefault();
        return string.Join("\n", new[]
        {
            $"Sitting: {(int)Services.Hub.Presence.Sitting.TotalMinutes} min. Coffees: {Store.State.Coffees}.",
            $"Reminders: {(next == null ? "none set" : $"{Store.State.Reminders.Count}, next {Services.ReminderTimes.Describe(next, DateTime.Now)}: {next.Text}")}.",
            $"Calendar: {(cal.Source == "none" ? "not connected (needs classic Outlook running)" : $"{cal.Today.Count} today via {cal.Source}")}.",
            $"Quiet mode: {(Services.Hub.InCall != null ? $"in a call ({Services.Hub.InCall})" : Services.Hub.FullScreen ? "full screen" : "off")}.",
        });
#else
        var nb = Services.Hub.Notes;
        var cal = Services.Hub.Calendar;
        return string.Join("\n", new[]
        {
            $"Sitting: {(int)Services.Hub.Presence.Sitting.TotalMinutes} min. Coffees: {Store.State.Coffees}.",
            $"Notes: {nb.Name}{(nb.Linked ? $", {nb.OpenChecks.Count + nb.Open.Count()} open to-dos" : " (not set up)")}{(nb.Linked && !nb.Live ? " (app closed)" : "")}.",
            $"Calendar: {(cal.Source == "none" ? "not connected" : $"{cal.Today.Count} today via {cal.Source}")}.",
            $"Claude Code: {(Services.ClaudeWatch.Installed() ? $"{Services.Hub.Claude.Sessions.Count} session(s) seen" : "not connected")}{(Services.Hub.Claude.Listening ? "" : ", listener down")}.",
            Services.Hub.Where.Summary(details: true),   // a local bubble, so the network details are fine here
            $"Quiet mode: {(Services.Hub.InCall != null ? $"in a call ({Services.Hub.InCall})" : Services.Hub.FullScreen ? "full screen" : "off")}.",
        });
#endif
    }

    public void Quit()
    {
#if !LITE
        Services.Lifeline.Ended("quit");   // a clean exit: nothing to report next start, and the watchdog stands down
#endif
        Services.Hub.Stop();
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        Store.SaveState();
        Shutdown();
    }

    /// <summary>A tiny hood with two eyes, drawn at runtime so there's no icon file to maintain.</summary>
    static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(System.Drawing.Color.Transparent);
            using var hood = new SolidBrush(System.Drawing.Color.FromArgb(0x34, 0x42, 0x6A));
            g.FillEllipse(hood, 1, 1, 30, 30);
            g.FillEllipse(Brushes.Black, 6, 8, 20, 18);
            g.FillEllipse(Brushes.White, 11, 14, 4, 6);
            g.FillEllipse(Brushes.White, 18, 14, 4, 6);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }
}

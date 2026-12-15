using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms = System.Windows.Forms;

namespace Vex;

/// <summary>
/// The jet pack, a rare idle pick (rarer than juggling). He puts his mug down beside him, straps on a small jet pack
/// (two canisters on his back), lights it with a flame and little smoke puffs, lifts off and flies about the desktop
/// for about JetpackSeconds with a wobble, now and then (JetpackLoopChance) a loop-the-loop, then lands back by his
/// mug, unstraps, picks the mug up and looks pleased with himself.
///
/// It's his own Mode (Flying), like climbing, since he leaves the floor. While he's up, the mug waits on the floor in a
/// tiny window of its own (ParkedMug: click-through, kept out of screen captures), since his window goes with him.
/// He keeps to his own monitor, within JetpackRange of his spot, under JetpackMaxHeight, and clear of the window you're
/// in (lower if it's above him, to one side if it's beside him); no room, no flight.
///
/// Out of the way: he only takes off with no chat, nudge, bubble, daemon, call or full screen, not napping, asleep for
/// the night, at lunch or at the laptop, on the taskbar (not perched), with you not locked away. Mid-flight, the chat,
/// a nudge or bubble, a call, lunch, the laptop, a good night or the window you're in coming over him bring him straight
/// back down to his mug; a full-screen app, hiding him or locking the PC puts him back on the floor at once (he's
/// vanishing anyway). Picked up mid-flight, the pack and the parked mug simply go and the mug's back in his mitten.
/// The flame and smoke are drawn in his own window, so they never show in screen shares either.
/// </summary>
public partial class VexWindow
{
    const double JetPrep = 1.6;          // mug down and pack on
    const double JetIgnite = 0.8;        // flame lit, then lift-off
    const double JetPutAway = 2.2;       // after landing: flame out, pack off, mug back up
    const double JetLoopTime = 1.3, JetLoopRadius = 42;   // a loop-the-loop: seconds, and DIP
    const double JetSpin = -78;          // the Lean centre while flying, from his feet's origin: the middle of his body, so he turns about it
    static readonly (double X, double Y) StrapL = (42, 96), StrapR = (78, 96);   // mittens holding the straps (rig units)

    List<(double T, double X, double Alt)> jetPath = new();   // flight keypoints: seconds into the flight, x (pixels), height (DIP)
    bool jetOn;                          // the pack is out (so it needs tidying away if something else takes over)
    double jetStart, jetFly, jetX0, jetLo, jetHi;
    int jetFacing0;
    double jetLoopAt = -1; int jetLoopDir = 1;   // flight time the loop starts, or -1 for none
    double jetDownAt = -1, jetDownFromX, jetDownFromAlt, jetDownFor;   // called down early: when, from where, and how long the way down takes
    double jetLanded = -1;               // seconds into the act that he touched down, or -1
    double jetAlt, jetVx, jetVAlt;       // current height (DIP) and speeds (DIP/s), for the pose
    double nextJetCheck, nextPuff, lastPuffFrame;
    int puffSide;
    ParkedMug? parkedMug;

    /// <summary>One smoke puff, kept in screen coordinates so it hangs where it was let out.</summary>
    sealed class Puff
    {
        public Ellipse Shape = null!;
        public TranslateTransform Move = new();
        public ScaleTransform Size = new();
        public double X, Y, Vx, Vy, Born = -99;
    }
    readonly List<Puff> puffs = new();
    const double PuffLife = 0.8;

    /// <summary>Smoke still drifting off after he's landed: worth full frame rate (VexPace.cs).</summary>
    bool PuffsLively => now - lastPuffAt < PuffLife;
    double lastPuffAt = -99;

    /// <summary>
    /// Nothing else wants him and nothing would hide him: free to take off. The idle picker also wants the setting on;
    /// being asked in chat doesn't (VexSkills.cs).
    /// </summary>
    bool JetpackFree() =>
        mode == Mode.Idle && chat == null && currentNudge == null && Bubble.Visibility != Visibility.Visible && !thinking
        && !daemonOut && !AtLunch && !Coding && !CodingWanted() && !NightSleeping && !napping && !Perched && !peeking
        && !hidden && !autoHidden && !Services.Hub.Quiet && !Services.Hub.Presence.Locked;

    /// <summary>
    /// The airspace he can use from where he stands: an x range on his monitor (pixels) and a ceiling (DIP above the
    /// floor), kept clear of the window you're working in. Null if there isn't enough of it to be worth the fuel.
    /// </summary>
    (double Lo, double Hi, double MaxAlt)? JetpackRoom(Forms.Screen scr)
    {
        if (Perched || peeking) return null;
        var c = Store.Config;
        var wa = scr.WorkingArea;
        double half = BodyHalfW * S, margin = 12 * S, floor = wa.Bottom;
        double maxAlt = Math.Min(c.JetpackMaxHeight, (floor - wa.Top) / S - BodyH - 20);
        var fg = ForegroundRect();
        if (fg is { } r)
        {
            if (Overlaps(r, x, floor)) return null;   // it's over him: he's about to dodge, not fly
            // Above him: fly lower, under it.
            if (r.Left < x + half + margin && r.Right > x - half - margin && r.Bottom <= floor)
                maxAlt = Math.Min(maxAlt, (floor - r.Bottom) / S - BodyH - 15);
        }
        if (maxAlt < 110) return null;
        double range = Math.Max(0, c.JetpackRange) * S;
        double lo = Math.Max(wa.Left + half + margin, x - range), hi = Math.Min(wa.Right - half - margin, x + range);
        // Beside him and reaching into the height he'd fly at: keep to his side of it.
        if (fg is { } f && f.Top < floor && f.Bottom > floor - (maxAlt + BodyH) * S)
        {
            if (f.Right <= x) lo = Math.Max(lo, f.Right + half + margin);
            else if (f.Left >= x) hi = Math.Min(hi, f.Left - half - margin);
        }
        return (Math.Min(lo, x), Math.Max(hi, x), maxAlt);
    }

    /// <summary>Off he goes: plans the flight, then FlyStep and JetpackPose take it from there.</summary>
    void StartJetpack((double Lo, double Hi, double MaxAlt) room)
    {
        var c = Store.Config;
        jetOn = true; jetStart = now; jetX0 = x; jetFacing0 = facing;
        jetLo = room.Lo; jetHi = room.Hi;
        jetFly = Math.Max(3, c.JetpackSeconds);
        jetDownAt = -1; jetLanded = -1; jetAlt = jetVx = jetVAlt = 0; nextJetCheck = now + 0.3; nextPuff = 0;
        act = Act.None; sitSub = Act.None; pendingAct = Act.None;
        mode = Mode.Flying;
        PlanFlight(room.MaxAlt);
        Hurry();
        Store.Log($"Jet pack: off he goes, {jetFly:0.#} s, up to {room.MaxAlt:0} DIP, {(jetLoopAt >= 0 ? "with" : "no")} loop");
    }

    /// <summary>
    /// The flight as a few keypoints joined smoothly: up beside his spot, a tour of two or three points around his
    /// airspace (each well away from the last), back over the mug and down. The loop, if any, starts at the first point.
    /// </summary>
    void PlanFlight(double maxAlt)
    {
        bool loop = rng.NextDouble() < Store.Config.JetpackLoopChance && maxAlt >= 2 * JetLoopRadius + 120
                    && (jetHi - jetLo) / S >= 3 * JetLoopRadius;
        var pts = new List<(double T, double X, double Alt)>
        {
            (0, jetX0, 0),
            (0.9, Math.Clamp(jetX0 + facing * 15 * S, jetLo, jetHi), Math.Min(maxAlt, 90 + rng.NextDouble() * 40)),
        };
        int n = jetFly >= 5 ? 3 : 2;
        double t0 = 0.9, t1 = jetFly - 1.3, lastX = jetX0;
        for (int i = 1; i < n; i++)
        {
            // Of a few random spots, the one furthest from the last, so he actually goes places.
            double px = lastX;
            for (int k = 0; k < 4; k++)
            {
                double cand = jetLo + rng.NextDouble() * (jetHi - jetLo);
                if (Math.Abs(cand - lastX) > Math.Abs(px - lastX)) px = cand;
            }
            double top = loop && i == 1 ? maxAlt - 2 * JetLoopRadius : maxAlt;
            pts.Add((t0 + (t1 - t0) * i / n, px, top * (0.55 + 0.45 * rng.NextDouble())));
            lastX = px;
        }
        pts.Add((t1, Math.Clamp(jetX0 - facing * 10 * S, jetLo, jetHi), Math.Min(maxAlt, 70)));   // over the mug
        pts.Add((jetFly, jetX0, 0));
        jetPath = pts;

        jetLoopAt = -1;
        if (loop)
        {
            jetLoopAt = pts[2].T;
            var (a, _) = PathAt(jetLoopAt - 0.05);
            var (b, _) = PathAt(jetLoopAt + 0.05);
            jetLoopDir = b >= a ? 1 : -1;   // loops the way he's going
        }
    }

    /// <summary>Where the planned flight has him (x in pixels, height in DIP) a given time into it: Catmull-Rom through the keypoints.</summary>
    (double X, double Alt) PathAt(double ft)
    {
        var p = jetPath;
        int i = 0;
        while (i < p.Count - 2 && ft >= p[i + 1].T) i++;
        var p0 = p[Math.Max(i - 1, 0)]; var p1 = p[i]; var p2 = p[i + 1]; var p3 = p[Math.Min(i + 2, p.Count - 1)];
        double u = Math.Clamp((ft - p1.T) / Math.Max(0.01, p2.T - p1.T), 0, 1);
        static double Cr(double a, double b, double c, double d, double v) =>
            0.5 * (2 * b + (c - a) * v + (2 * a - 5 * b + 4 * c - d) * v * v + (3 * b - a - 3 * c + d) * v * v * v);
        return (Math.Clamp(Cr(p0.X, p1.X, p2.X, p3.X, u), jetLo, jetHi), Math.Max(0, Cr(p0.Alt, p1.Alt, p2.Alt, p3.Alt, u)));
    }

    /// <summary>Where he is a given time into the flight, loop and early descent included, and how far round the loop he's turned.</summary>
    (double X, double Alt, double Spin) FlightAt(double ft)
    {
        if (jetDownAt >= 0)
        {
            // Called down: straight back over to the mug and down, quickly but not in a heap.
            double u = Smooth((ft - jetDownAt) / jetDownFor);
            return (Lerp(jetDownFromX, jetX0, u), jetDownFromAlt * (1 - u), 0);
        }
        var (px, alt) = PathAt(ft);
        double spin = 0;
        if (jetLoopAt >= 0 && ft > jetLoopAt && ft < jetLoopAt + JetLoopTime)
        {
            // Forward and up, over the top upside down, and back down: a circle on top of where he was going anyway.
            double u = (ft - jetLoopAt) / JetLoopTime, a = 2 * Math.PI * u;
            px = Math.Clamp(px + jetLoopDir * JetLoopRadius * S * Math.Sin(a), jetLo, jetHi);
            alt += JetLoopRadius * (1 - Math.Cos(a));
            spin = -jetLoopDir * 360 * u;   // head towards the middle of the loop the whole way round
        }
        return (px, alt, spin);
    }

    /// <summary>
    /// Something wants him (the chat, a nudge, lunch…): come straight down to the mug, then put the pack away as usual.
    /// Still on the ground, he just skips to putting it away.
    /// </summary>
    void JetpackDown(string why)
    {
        if (!jetOn || jetLanded >= 0 || jetDownAt >= 0) return;
        double ft = now - jetStart - JetPrep - JetIgnite;
        Store.Log($"Jet pack: came down early ({why}).");
        if (ft < 0) { jetLanded = now - jetStart; return; }
        jetDownAt = ft; jetDownFromX = x; jetDownFromAlt = jetAlt;
        jetDownFor = 0.45 + 0.5 * Math.Clamp(jetAlt / 250, 0, 1);
    }

    /// <summary>Gone at once (full screen, hidden, locked): back on the floor by his mug, pack away, no fuss; nobody's watching.</summary>
    void JetpackOff(string why)
    {
        Store.Log($"Jet pack: put away at once ({why}).");
        x = jetX0; y = ScreenAt(x).WorkingArea.Bottom; facing = jetFacing0;
        JetpackTidy();
    }

    /// <summary>The pack's put away, however it ended: parked mug back in his mitten, everything hidden, and he's on his feet.</summary>
    void JetpackTidy()
    {
        jetOn = false;
        parkedMug?.Hide();
        Mug.Visibility = Visibility.Visible;
        Jetpack.Opacity = 0; JetpackStraps.Opacity = 0; JetFlames.Opacity = 0; JetpackT.Y = 0;
        if (mode == Mode.Flying) mode = Mode.Idle;
        nextWander = now + 6;
        nextAct = now + 12 + rng.NextDouble() * 25;
    }

    /// <summary>Called every frame while he's Flying: moves him along the flight, and keeps an eye on whether he should come down.</summary>
    void FlyStep(double dt)
    {
        if (!jetOn) { mode = Mode.Idle; return; }
        if (hidden || autoHidden || Services.Hub.FullScreen || Services.Hub.Presence.Locked) { JetpackOff(hidden ? "hidden" : autoHidden || Services.Hub.FullScreen ? "full screen" : "locked"); return; }
        if (JetpackWanted() is { } why) JetpackDown(why);

        var wa = ScreenAt(x).WorkingArea;
        double t = now - jetStart, ft = t - JetPrep - JetIgnite;
        double ox = x, oAlt = jetAlt;
        if (jetLanded >= 0 || ft < 0) { x = jetX0; y = wa.Bottom; jetAlt = 0; }
        else
        {
            bool down = jetDownAt >= 0 ? ft - jetDownAt >= jetDownFor : ft >= jetFly;
            if (down) { Touchdown(t); y = ScreenAt(x).WorkingArea.Bottom; }
            else
            {
                var (px, alt, _) = FlightAt(ft);
                x = px; jetAlt = alt; y = wa.Bottom - alt * S;
                if (parkedMug == null || !parkedMug.IsVisible) ParkMug();   // lift-off: the mug stays behind
                parkedMug?.Put(jetX0 + jetFacing0 * 33 * S, wa.Bottom + (125 - 148.5) * S, jetFacing0, MugLevel(), raise: now >= nextTopmost - 0.05);
            }
        }
        if (dt > 0)
        {
            // Speeds for the pose (tilt into the turn, flame on the climb), lightly smoothed.
            double k = Math.Min(1, dt * 8);
            jetVx += ((x - ox) / S / dt - jetVx) * k;
            jetVAlt += ((jetAlt - oAlt) / dt - jetVAlt) * k;
        }
        // Facing where he's going; the way he stood for the landing, so he comes down exactly by his mug.
        if (jetLanded < 0 && ft > 0 && (jetDownAt >= 0 || ft < jetFly - 1.3)) { if (jetVx > 50) facing = 1; else if (jetVx < -50) facing = -1; }
        if (jetLanded >= 0 && t - jetLanded >= JetPutAway) { JetpackTidy(); return; }
    }

    /// <summary>Back on the floor by his mug: the parked mug is swapped for his own, set down in the same spot.</summary>
    void Touchdown(double t)
    {
        jetLanded = t; jetAlt = 0;
        x = jetX0; facing = jetFacing0;
        parkedMug?.Hide();
        Mug.Visibility = Visibility.Visible;
        squashUntil = now + 0.16; squashAmp = 0.07;
    }

    /// <summary>The mug's own little window takes over on the floor, exactly where his was set down.</summary>
    void ParkMug()
    {
        try
        {
            parkedMug ??= new ParkedMug();
            Mug.Visibility = Visibility.Hidden;
        }
        catch (Exception ex) { Store.Log($"Jet pack: couldn't park the mug ({ex.Message})."); }
    }

    /// <summary>Why he should come down now, or null. The window-over-him check is kept to every 0.3 s, like dodging.</summary>
    string? JetpackWanted()
    {
        if (jetLanded >= 0 || jetDownAt >= 0) return null;
        if (chat != null) return "chat";
        if (currentNudge != null || Bubble.Visibility == Visibility.Visible) return "bubble";
        if (thinking) return "thinking";
        if (AtLunch) return "lunch";
        if (NightSleeping) return "good night";
        if (CodingWanted()) return "laptop";
        if (Services.Hub.InCall != null) return "call";
        if (now < nextJetCheck) return null;
        nextJetCheck = now + 0.3;
        if (ForegroundRect() is { } r && Overlaps(r, x, y)) return "window over him";
        return null;
    }

    /// <summary>A rig point (inside the breathing group) on screen, physical pixels, allowing for facing and lean.</summary>
    (double X, double Y) RigToWorld(double px, double py)
    {
        double fx = 60 + facing * (px - 60), fy = py + Breath.Y;
        double cx = 60 + Lean.CenterX, cy = 150 + Lean.CenterY, a = Lean.Angle * Math.PI / 180;
        double rx = cx + (fx - cx) * Math.Cos(a) - (fy - cy) * Math.Sin(a);
        double ry = cy + (fx - cx) * Math.Sin(a) + (fy - cy) * Math.Cos(a);
        return (x + (rx - 60) * S, y + (ry + Bob.Y - 148.5) * S);
    }

    /// <summary>
    /// The jet pack pose, every frame (after the parachute's): mug down, pack on, ignition, flying (tilting into turns,
    /// wobbling, the loop), landing and putting it all away. Also the smoke puffs. Tidies away if something else
    /// (being picked up, a hop) took him out of Flying.
    /// </summary>
    void JetpackPose(ref double eyeCap, ref double? turnOverride, ref double? lookY)
    {
        Breath.X = 0;
        UpdatePuffs();
        if (jetOn && mode != Mode.Flying) JetpackTidy();
        if (!jetOn) return;

        double t = now - jetStart, ft = t - JetPrep - JetIgnite;
        double tl = jetLanded >= 0 ? t - jetLanded : -1;
        bool airborne = ft >= 0 && jetLanded < 0;

        // Bending down for the mug: putting it down first, picking it up at the end.
        double m, crouch;
        if (t < 0.6) { m = Smooth(t / 0.6); crouch = m; }
        else { m = 1; crouch = t < 1.2 ? 1 - Smooth((t - 0.6) / 0.6) : 0; }
        if (tl >= 0)
        {
            if (tl > 1.1) { m = Math.Min(m, 1 - Smooth((tl - 1.1) / 0.6)); crouch = m; }
            else if (tl > 0.7) crouch = Math.Max(crouch, Smooth((tl - 0.7) / 0.4));
        }
        double flame = t < JetPrep ? 0 : Smooth((t - JetPrep) / 0.3);
        if (tl >= 0) flame *= 1 - Smooth(tl / 0.35);
        double ignite = t >= JetPrep && ft < 0 ? Smooth((t - JetPrep) / 0.3) : 0;   // gathering himself on the pad
        Breath.Y += 7 * crouch + 3 * ignite;

        // The pack: slides up into place, a tug on the straps, then slides away again after landing.
        double pack = Smooth((t - 0.5) / 0.6);
        if (tl >= 0) pack = Math.Min(pack, 1 - Smooth((tl - 0.4) / 0.6));
        Jetpack.Opacity = JetpackStraps.Opacity = pack;
        JetpackT.Y = 10 * (1 - pack);

        // Flame: flickers, and burns harder on the way up.
        double thrust = airborne ? 0.9 + 0.35 * Math.Clamp(jetVAlt / 150, -0.5, 1) : 0.85;
        double flicker = 1 + 0.12 * Math.Sin(now * 47) + 0.07 * Math.Sin(now * 83 + 1);
        JetFlames.Opacity = flame > 0.02 ? 1 : 0;
        JetFlameS.ScaleY = flame * thrust * flicker;
        JetFlameS.ScaleX = 0.8 + 0.2 * flame;

        // Mittens: the right one goes down with the mug and comes back for it; both hold the straps in between.
        var withMug = (X: RightRest.X + 13 * m, Y: RightRest.Y + m * (42 - Breath.Y));
        (double X, double Y) L, R;
        double tug = 3 * Bump((t - 1.2) / 0.3);
        if (tl < 0)
        {
            R = t < 0.6 ? withMug : Lerp(withMug, StrapR, Smooth((t - 0.6) / 0.6));
            L = Lerp(LeftRest, StrapL, Smooth((t - 0.4) / 0.6));
            L.Y += tug; R.Y += tug;
        }
        else
        {
            double off = Smooth((tl - 0.3) / 0.6);
            L = Lerp(StrapL, LeftRest, off);
            R = Lerp(StrapR, withMug, off);
        }
        if (airborne)
        {
            // Mittens out a little for balance, more so round the loop.
            double spread = 2 + 2 * Math.Sin(now * 5);
            L.X -= spread; R.X += spread;
        }
        LeftGloveT.X = L.X - LeftRest.X; LeftGloveT.Y = L.Y - LeftRest.Y;
        RightGloveT.X = R.X - RightRest.X; RightGloveT.Y = R.Y - RightRest.Y;

        // Mug on the floor beside him (as for juggling) until lift-off; the parked mug has it from there to touchdown.
        MugT.X = 13 * m; MugT.Y = m * (42 - Breath.Y) + (1 - m) * MugT.Y;
        MugR.Angle = 0;

        // The engine catching: a little shudder before lift-off (the mug, on the floor, is held still against it).
        if (ignite > 0) { Breath.X = 0.7 * ignite * Math.Sin(now * 70); MugT.X -= Breath.X; }

        if (airborne)
        {
            double spin = jetDownAt >= 0 ? 0 : FlightAt(ft).Spin;
            double k = Smooth(ft / 0.4) * (jetDownAt >= 0 ? 1 : Smooth((jetFly - ft) / 0.4));   // straighten up to land
            double tilt = Math.Clamp(jetVx / 14, -22, 22);
            double wobble = 4 * Math.Sin(now * 6.3) + 2 * Math.Sin(now * 11.7);
            Lean.CenterY = JetSpin;
            Lean.Angle = k * (tilt + wobble) + spin;
            double dangle = Math.Sin(now * 3.1);
            LeftFootT.Y = k * (2.5 + 1.5 * dangle); RightFootT.Y = k * (2.5 - 1.5 * dangle);
            LeftFootT.X = -1.5 * k; RightFootT.X = 1.5 * k;
            Shadow.Opacity = 0.5 * (1 - Smooth(jetAlt / 40));
            // Concentrating, eyes where he's going; wide open round the loop.
            turnOverride = 22 * k; lookY = 0.5;
            if (spin == 0) eyeCap = Math.Min(eyeCap, 0.82);
        }

        // Smoke: little puffs from the nozzles while the flame's going, which hang where they were let out.
        if (flame > 0.3 && now >= nextPuff)
        {
            nextPuff = now + 0.06;
            puffSide ^= 1;
            var (wx, wy) = RigToWorld(puffSide == 0 ? 28 : 92, 121 + JetpackT.Y);
            AddPuff(wx, wy, airborne ? 70 : 20);
        }

        // Eyes: on the mug going down, on the straps, a determined squint for the countdown, then (landed) down for
        // the mug and a pleased half-blink to finish.
        if (t < 0.6) { turnOverride = 0; lookY = 1 + 2.5 * crouch; }
        else if (t < JetPrep && tl < 0) { turnOverride = -6; lookY = 3; }
        else if (ignite > 0) { turnOverride = 0; lookY = -0.5; eyeCap = Math.Min(eyeCap, 1 - 0.35 * ignite); }
        else if (tl >= 0)
        {
            turnOverride = 0; lookY = tl < 1.7 ? 2.5 * Math.Max(crouch, 0.4) : 0.5;
            eyeCap = Math.Min(eyeCap, 1 - 0.45 * Bump((tl - 1.6) / 0.6));
        }
    }

    /// <summary>One smoke puff at a screen point, heading down from the nozzle (DIP/s) and spreading as it goes.</summary>
    void AddPuff(double wx, double wy, double down)
    {
        if (puffs.Count == 0)
            for (int i = 0; i < 18; i++)
            {
                var p = new Puff();
                p.Shape = new Ellipse
                {
                    Width = 10, Height = 10, Opacity = 0, IsHitTestVisible = false, RenderTransformOrigin = new Point(0.5, 0.5),
                    Fill = new RadialGradientBrush(Color.FromArgb(0xC0, 0xEE, 0xEE, 0xEA), Color.FromArgb(0, 0xC8, 0xC8, 0xC4)),
                    RenderTransform = new TransformGroup { Children = { p.Size, p.Move } },
                };
                Canvas.SetLeft(p.Shape, -5); Canvas.SetTop(p.Shape, -5);
                Puffs.Children.Add(p.Shape);
                puffs.Add(p);
            }
        // The oldest one goes round again.
        Puff q = puffs[0];
        foreach (var p in puffs) if (p.Born < q.Born) q = p;
        q.X = wx; q.Y = wy; q.Born = now; lastPuffAt = now;
        q.Vx = (rng.NextDouble() * 2 - 1) * 22 * S; q.Vy = down * S;
    }

    /// <summary>Moves and fades the puffs (in his window's own coordinates, worked out from where he is now).</summary>
    void UpdatePuffs()
    {
        double dt = Math.Min(0.1, Math.Max(0, now - lastPuffFrame));
        lastPuffFrame = now;
        if (puffs.Count == 0) return;
        double floor = ScreenAt(x).WorkingArea.Bottom;
        foreach (var p in puffs)
        {
            double age = now - p.Born;
            if (age >= PuffLife) { p.Shape.Opacity = 0; continue; }
            double damp = Math.Exp(-3 * dt);
            p.Vx *= damp; p.Vy *= damp;
            p.X += p.Vx * dt; p.Y += p.Vy * dt;
            if (p.Y > floor - 3 * S)
            {
                // Hits the ground: spreads out along it instead.
                p.Y = floor - 3 * S;
                if (Math.Abs(p.Vx) < 30 * S) p.Vx = (p.Vx >= 0 ? 1 : -1) * 45 * S;
                p.Vy = 0;
            }
            double u = age / PuffLife;
            p.Size.ScaleX = p.Size.ScaleY = 0.5 + 1.4 * u;
            p.Shape.Opacity = 0.6 * (1 - u) * Math.Min(1, age / 0.06);
            p.Move.X = RigCx + (p.X - x) / S;
            p.Move.Y = SoleY + (p.Y - y) / S;
        }
    }

    /// <summary>[[show: jetpack]], once the chat is closed and he's free (VexSkills.cs). Null if he's off, else why not.</summary>
    string? ShowJetpack()
    {
        if (daemonOut) return "Not while my daemon's out. It'd want a go.";
        if (NightSleeping) return "Not at this hour.";
        if (Perched) return "Not from up here. I need the floor to take off.";
        if (JetpackRoom(ScreenAt(x)) is not { } room) return "No room to fly here.";
        StartJetpack(room);
        return null;
    }
}

/// <summary>
/// His mug, left on the floor while he flies about with the jet pack (VexJetpack.cs): a tiny window of its own, drawn
/// like the mug in his rig (without the steam), level and all. Click-through everywhere (it's only being looked after),
/// never focused, not in Alt-Tab, and kept out of screen captures like Vex.
/// </summary>
sealed class ParkedMug : Window
{
    // Window size in DIPs, and where the mug's top-left corner (as drawn in his rig) sits in it; room either side for
    // the handle, since it's mirrored when he faces the other way.
    const double W = 60, H = 32, OriginX = 30, OriginY = 6;

    readonly ScaleTransform flip = new();
    readonly Rectangle coffee;
    IntPtr hwnd;
    int lastLeft = int.MinValue, lastTop;

    public ParkedMug()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
        Width = W; Height = H; Left = -32000; Top = -32000; Title = "Vex mug"; Focusable = false; IsHitTestVisible = false;

        // The same shapes as Mug in VexWindow.xaml.
        var mug = new Canvas { RenderTransform = new TransformGroup { Children = { flip, new TranslateTransform(OriginX, OriginY) } } };
        var handle = new Ellipse { Width = 9, Height = 11, Stroke = new SolidColorBrush(Color.FromRgb(0xD8, 0xD1, 0xC3)), StrokeThickness = 2.6 };
        Canvas.SetLeft(handle, 12.5); Canvas.SetTop(handle, 7.5);
        var body = new Rectangle
        {
            Width = 15.5, Height = 19, RadiusX = 3, RadiusY = 3,
            Fill = new LinearGradientBrush(new GradientStopCollection
            {
                new GradientStop(Color.FromRgb(0xF6, 0xF3, 0xEC), 0), new GradientStop(Color.FromRgb(0xE4, 0xDE, 0xD2), 0.6),
                new GradientStop(Color.FromRgb(0xB3, 0xAB, 0x9B), 1),
            }, new Point(0, 0), new Point(1, 0)),
        };
        Canvas.SetTop(body, 4);
        var inside = new Rectangle { Width = 11, Height = 14.5, RadiusX = 1.5, RadiusY = 1.5, Fill = new SolidColorBrush(Color.FromRgb(0xA4, 0x9C, 0x8E)) };
        Canvas.SetLeft(inside, 2.25); Canvas.SetTop(inside, 6.25);
        coffee = new Rectangle { Width = 11, Height = 14.5, RadiusX = 1.5, RadiusY = 1.5, Fill = new SolidColorBrush(Color.FromRgb(0x5B, 0x35, 0x21)) };
        Canvas.SetLeft(coffee, 2.25); Canvas.SetTop(coffee, 6.25);
        mug.Children.Add(handle); mug.Children.Add(body); mug.Children.Add(inside); mug.Children.Add(coffee);
        Content = new Canvas { IsHitTestVisible = false, Children = { mug } };

        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            var ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE);
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, ex | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | Native.WS_EX_TRANSPARENT);
            if (Store.Config.HideFromScreenCapture) Native.SetWindowDisplayAffinity(hwnd, Native.WDA_EXCLUDEFROMCAPTURE);
        };
    }

    /// <summary>
    /// Shows it (if need be) with the mug's top-left corner, as drawn in his rig before mirroring, at (ox, oy) in
    /// physical pixels, mirrored for <paramref name="facing"/>, at the given level (0–1). <paramref name="raise"/> puts
    /// it back on top.
    /// </summary>
    public void Put(double ox, double oy, int facing, double level, bool raise)
    {
        flip.ScaleX = facing;
        double h = 14.5 * Math.Clamp(level, 0, 1);
        coffee.Height = h;
        Canvas.SetTop(coffee, 6.25 + 14.5 - h);
        if (!IsVisible) { Show(); lastLeft = int.MinValue; }
        if (hwnd == IntPtr.Zero) return;
        double k = 1;
        try { k = VisualTreeHelper.GetDpi(this).DpiScaleX; } catch { }
        if (k <= 0) k = 1;
        int left = (int)Math.Round(ox - OriginX * k), top = (int)Math.Round(oy - OriginY * k);
        if (!raise && left == lastLeft && top == lastTop) return;
        Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, left, top, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        lastLeft = left; lastTop = top;
    }
}

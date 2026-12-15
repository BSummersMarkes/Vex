using System;

namespace Vex;

/// <summary>
/// The parachute. On a long fall (dropped by you, or dropping off a window top: anything that falls, VexPerch.cs) a
/// small parachute pops open out of his back once he's fallen ParachuteOpenAfter, and he drifts down at
/// ParachuteSpeed, swaying gently under it like a pendulum (the canopy holds still, he swings below it). On landing it
/// sags, slides off to one side and folds away, and instead of the usual mildly put-out landing he gives a dry,
/// slightly smug look: half-lidded, chin up. Falls shorter than ParachuteMinDrop (to the taskbar, from where the fall
/// started) skip it and just fall as before; so does landing on a window top before it's had time to open.
/// Parachute (config.json) switches it off. Picked up mid-drift, it simply folds away.
/// </summary>
public partial class VexWindow
{
    const double ChutePop = 0.35;       // seconds for the canopy to pop open
    const double ChuteFold = 0.9;       // seconds for it to sag and fold away after landing
    const double SmugTime = 2.6;        // how long the smug look lasts
    const double ChutePivot = -190;     // the canopy's middle, relative to his feet (rig units): what he swings from

    double fallTopY = double.NaN;       // where this fall began (physical pixels); NaN when he isn't falling
    bool chuteWanted;                   // this fall is long enough for the parachute
    double chuteOpenAt = -1;            // when it popped open; -1 while it's not open
    double chuteFoldAt = -99, smugAt = -99;
    int chuteFoldSide = 1;              // which way the collapsing canopy slides off

    bool ChuteOpen => chuteOpenAt >= 0;

    /// <summary>Folding up after landing, or looking pleased with himself: worth full frame rate (VexPace.cs).</summary>
    bool ChuteLively => now - chuteFoldAt < ChuteFold || now - smugAt < SmugTime;

    /// <summary>
    /// Called from FallStep each frame. Notes where the fall began (and so whether it earns a parachute), pops the
    /// parachute when he's far enough down, and once it's open moves him itself. Returns true if it moved him (the
    /// normal falling physics are skipped then).
    /// </summary>
    bool ChuteStep(System.Drawing.Rectangle wa, double dt)
    {
        if (double.IsNaN(fallTopY))
        {
            fallTopY = y;
            chuteWanted = Store.Config.Parachute && wa.Bottom - y >= Math.Max(0, Store.Config.ParachuteMinDrop) * S;
        }
        if (!ChuteOpen)
        {
            // Pops partway down, only while there's still room below for it to be worth seeing.
            if (chuteWanted && vy > 0 && y - fallTopY >= Math.Max(0, Store.Config.ParachuteOpenAfter) * S && wa.Bottom - y > 60 * S)
            {
                chuteOpenAt = now; chuteWanted = false;
                Hurry();
            }
            return false;
        }

        // Under the canopy: the fall slows quickly to a gentle drift (the jolt of it opening), any fling dies away,
        // and he wanders a little from side to side in time with the sway.
        double target = Math.Max(10, Store.Config.ParachuteSpeed) * S;
        vy += (target - vy) * Math.Min(1, dt * 3.5);
        y += vy * dt;
        flingVx *= Math.Pow(0.03, dt);
        x += (flingVx + Math.Cos(ChutePhase()) * 14 * S * SwayRoom(wa)) * dt;
        return true;
    }

    double ChutePhase() => (now - chuteOpenAt) * 1.7;

    /// <summary>The sway dies away over the last stretch, so his feet aren't off to one side when they touch down.</summary>
    double SwayRoom(System.Drawing.Rectangle wa) => Math.Clamp((wa.Bottom - y) / (120 * S), 0, 1);

    /// <summary>
    /// Called by Land: if he came down under the parachute, it starts folding away and he looks smug. True if so, in
    /// which case Land skips the bounce and the usual remarks.
    /// </summary>
    bool ChuteLands()
    {
        if (!ChuteOpen) return false;   // (a bounce is still the same fall: ChutePose forgets it once he's stopped)
        chuteOpenAt = -1; chuteFoldAt = now; smugAt = now;
        chuteFoldSide = rng.NextDouble() < 0.5 ? -1 : 1;
        vy = 0;
        return true;
    }

    /// <summary>
    /// What he says on a parachute landing, now and then: dry and a little pleased with himself, never "Rude.". Coming
    /// down because you wanted him (the chat or a bubble), he keeps it to himself.
    /// </summary>
    void ChuteRemark(bool quiet, bool slip)
    {
        if (quiet && !slip) return;
        if (rng.NextDouble() < 0.4)
            Say(Pick("As planned.", "Nailed it.", "I always carry one. Obviously.", "Ten out of ten. Would fall again.", "Graceful. You may clap."), 3);
    }

    /// <summary>
    /// The parachute and everything that goes with it, layered over the falling pose each frame (after AirPose): the
    /// canopy popping open, him hanging from it swaying, the canopy folding away after landing, then the smug look.
    /// Also forgets the fall once he's no longer falling (picked up mid-air, say), folding away a canopy left open.
    /// </summary>
    void ChutePose(ref double eyeCap, ref double? turnOverride, ref double? lookY)
    {
        if (mode != Mode.Falling)
        {
            fallTopY = double.NaN; chuteWanted = false;
            if (ChuteOpen) { chuteOpenAt = -1; chuteFoldAt = now; chuteFoldSide = facing; }   // grabbed mid-drift: no smug look for that
        }

        if (ChuteOpen)
        {
            double t = now - chuteOpenAt;
            // Out of the pack: a quick bloom that overshoots a touch, wider than tall at first, like air filling it.
            double p = Math.Clamp(t / ChutePop, 0, 1);
            double bloom = p < 1 ? Smooth(p) + 0.12 * Math.Sin(Math.PI * p) : 1;
            Parachute.Opacity = Math.Min(1, p * 3);
            ChuteS.ScaleX = 0.15 + 0.85 * bloom + 0.05 * Math.Sin(Math.PI * Math.Min(1, p * 1.5));
            ChuteS.ScaleY = 0.1 + 0.9 * bloom;
            ChuteT.X = 0; ChuteT.Y = 0;

            // Hanging from it: a pendulum about the canopy, mittens up on the lines (the mug comes too, upright),
            // boots dangling, calm half-lidded eyes on where he's going to land.
            double k = Smooth(t / 0.4);
            var wa = ScreenAt(x).WorkingArea;
            double sway = Math.Max(0, Store.Config.ParachuteSway) * Math.Sin(ChutePhase()) * Smooth(t / 0.8) * SwayRoom(wa);
            Lean.CenterY = ChutePivot * k;   // eased over with the angle, or the flailing tilt would swing him wildly at the pop
            Lean.Angle = Lerp(Lean.Angle, sway, k);
            LeftGloveT.X = Lerp(LeftGloveT.X, 13, k); LeftGloveT.Y = Lerp(LeftGloveT.Y, -26, k);
            RightGloveT.X = MugT.X = Lerp(RightGloveT.X, -18, k);
            RightGloveT.Y = MugT.Y = Lerp(RightGloveT.Y, -24, k);
            MugR.Angle *= 1 - k;
            double dangle = Math.Sin(now * 2.2);
            LeftFootT.X = -2; RightFootT.X = 2;
            LeftFootT.Y = Lerp(LeftFootT.Y, 3 + dangle, k); RightFootT.Y = Lerp(RightFootT.Y, 3 - dangle, k);
            eyeCap = Math.Min(eyeCap, 1 - 0.3 * k);
            turnOverride = 0; lookY = 3 * k;
        }
        else
        {
            Lean.CenterY = 0;
            // Landed (or let go of): it sags, slides off sideways and fades, folding away behind him.
            double f = (now - chuteFoldAt) / ChuteFold;
            if (f >= 0 && f < 1)
            {
                double s = Smooth(f);
                Parachute.Opacity = 1 - Smooth((f - 0.45) / 0.55);
                ChuteS.ScaleX = 1 - 0.35 * s; ChuteS.ScaleY = 1 - 0.85 * s;
                ChuteT.X = chuteFoldSide * 30 * s; ChuteT.Y = 70 * s;
            }
            else Parachute.Opacity = 0;
        }

        // The landing: a dry, slightly smug look. Half-lidded, chin up, a small tilt of the head, and a satisfied
        // little nod halfway through. Only while he's just standing there.
        double ut = now - smugAt;
        if (ut < SmugTime && mode == Mode.Idle && act == Act.None)
        {
            double uk = Smooth(Math.Min(ut / 0.35, (SmugTime - ut) / 0.5));
            double nod = Bump((ut - 1.0) / 0.5);
            eyeCap = Math.Min(eyeCap, 1 - 0.48 * uk);
            turnOverride = 6 * uk; lookY = -1.2 * uk + 1.5 * nod;
            HoodT.Y += -0.8 * uk + nod;
            Lean.Angle += 2.5 * uk;
        }
    }
}

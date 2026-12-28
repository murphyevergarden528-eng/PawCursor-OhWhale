using System;
using System.IO;
using System.Windows.Forms;

// This does not inspect any document or process content; it only compares
// the desktop cursor handle already sampled by DesktopCat to the system I-beam.
internal sealed class TextHoverFade
{
    const double MinOpacity = 25;   // approximately 10 percent
    double entered, left, opacity = 255;
    bool active;

    public static bool IsTextCursor(IntPtr handle)
    {
        return handle != IntPtr.Zero && handle == Cursors.IBeam.Handle;
    }

    public void Reset() { entered = left = 0; active = false; opacity = 255; }

    public byte Step(bool enabled, bool textCursor, double delta)
    {
        if (!enabled) { Reset(); return 255; }
        double dt = Math.Max(0, Math.Min(.08, delta));
        if (textCursor)
        {
            entered = Math.Min(.09, entered + dt);
            left = 0;
            if (entered >= .09 - 1e-9) active = true;
        }
        else
        {
            entered = 0;
            left = Math.Min(.11, left + dt);
            if (left >= .11 - 1e-9) active = false;
        }
        double target = active ? MinOpacity : 255;
        opacity += (target - opacity) * (1 - Math.Exp(-(active ? 25 : 19) * dt));
        if (Math.Abs(target - opacity) < .45) opacity = target;
        return (byte)Math.Round(opacity);
    }

    internal static void Verify()
    {
        if (!IsTextCursor(Cursors.IBeam.Handle) || IsTextCursor(Cursors.Arrow.Handle) ||
            IsTextCursor(Cursors.Hand.Handle) || IsTextCursor(Cursors.WaitCursor.Handle) ||
            IsTextCursor(IntPtr.Zero)) throw new InvalidDataException("Text cursor classification");
        foreach(int fps in new[]{30,60,120})
        {
            double dt=1.0/fps; var f=new TextHoverFade();
            for (int i=0;i<Math.Max(1,fps/20);i++) if (f.Step(true,true,dt)!=255) throw new InvalidDataException("Text flicker");
            for (int i=0;i<fps;i++) f.Step(true,false,dt);
            byte k=255;
            for (int i=0;i<fps;i++){byte n=f.Step(true,true,dt);if(n>k) throw new InvalidDataException("Not fading");k=n;}
            if (k!=25) throw new InvalidDataException("Incorrect dim opacity");
            for (int i=0;i<Math.Max(1,fps/20);i++) if(f.Step(true,false,dt)!=25) throw new InvalidDataException("Brief pointer flicker");
            for (int i=0;i<fps;i++){byte n=f.Step(true,false,dt);if(n<k) throw new InvalidDataException("Not restoring");k=n;}
            if (k!=255 || f.Step(false,true,dt)!=255) throw new InvalidDataException("Opacity failed to restore");
        }
    }
}

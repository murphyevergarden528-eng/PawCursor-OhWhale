using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;

partial class DesktopCat
{
    readonly Kitten kitten = new Kitten();
    Cat model;
    WhaleMesh whale;

    void SetWhale(WhaleMesh value)
    {
        if (whale != null) whale.Dispose();
        whale = value;
    }
    int density;

    Task BeginRenderer()
    {
        return Task.FromResult(0);
    }

    void EndRenderer()
    {
        readingContext.Stop();
        SetWhale(null);
        if (model != null)
        {
            model.Dispose();
            model = null;
        }
    }

    Task<Pose> Render(Input input)
    {
        float unit = scale * dpi;
        var frame = new FrameInput
        {
            time = input.time,
            dt = input.dt,
            x = input.pointer.X - area.X,
            y = input.pointer.Y - area.Y,
            width = area.Width,
            height = area.Height,
            unit = unit * PetCatalog.MovementScale(selectedPet),
            press = input.press,
            scroll = input.scroll,
            volume = input.volume,
            toy = input.toy,
            grab = input.grab,
            busy = input.busy,
            reset = input.reset,
            fastRest = test,
            toyReaction = input.toyReaction,
            demo = input.demo
        };

        kitten.Step(frame);

        int need = unit > 1.85f ? 3 : 2;
        if (whale == null && (model == null || need != density))
        {
            if (model != null)
                model.Dispose();
            model = new Cat(need);
            density = need;
        }

        int ox = (int)Math.Round(kitten.x - side * .5);
        int oy = (int)Math.Round(kitten.y - side * .7);
        float drawX = (float)(kitten.x - ox);
        float drawY = (float)(kitten.y - oy);

        ClearDib();
        if (whale == null)
            model.DrawDirect(dibPixels, side, bmpGraphics, drawX, drawY, unit, coat, kitten.pose, input.time);
        else
            whale.DrawDirect(dibPixels, side, drawX, drawY, unit, kitten.pose, input.time, kitten.RenderStride, kitten.RenderLocomotion, kitten.WhaleMotion);

        var pose = new Pose
        {
            origin = new Point(area.X + ox, area.Y + oy),
            state = kitten.state,
            hit = kitten.hit,
            voice = kitten.voice
        };

        if (kitten.ball)
        {
            V grip = whale == null ? model.Grip : Axes.Camera.Turn(kitten.pose.yaw, kitten.pose.pitch, kitten.pose.roll).Transform(new V(0,6,27));
            pose.ball = new PointF(drawX + (float)(grip.x * unit), drawY + (float)((grip.y + 6) * unit));
        }

        return Task.FromResult(pose);
    }
}


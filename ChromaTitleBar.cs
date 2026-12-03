using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace GestionnaireDesTaches98;

internal static class ChromaTitleBar
{
    private const double HueDegreesPerSecond = 90;
    private const double SecondStopHueOffset = 60;
    private const double TransitionSeconds = 1.5;
    private const byte FullChannel = 255;

    private static readonly Color BlueStart = Color.FromRgb(0x00, 0x00, 0x80);
    private static readonly Color BlueEnd = Color.FromRgb(0x10, 0x84, 0xD0);
    private static readonly Stopwatch clock = new();

    private static LinearGradientBrush titleBrush = null!;
    private static bool isChroma;
    private static bool isAnimating;
    private static double hue;
    private static double mix;
    private static TimeSpan lastFrame;

    public static void Toggle()
    {
        titleBrush = (LinearGradientBrush)Application.Current.FindResource("ActiveTitleBrush");
        isChroma = !isChroma;
        if (!isAnimating)
        {
            isAnimating = true;
            clock.Restart();
            lastFrame = TimeSpan.Zero;
            CompositionTarget.Rendering += Animate;
        }
    }

    private static void Animate(object? sender, EventArgs e)
    {
        TimeSpan now = clock.Elapsed;
        double seconds = (now - lastFrame).TotalSeconds;
        lastFrame = now;

        hue = (hue + HueDegreesPerSecond * seconds) % 360;
        if (isChroma)
        {
            mix = Math.Min(1, mix + seconds / TransitionSeconds);
        }
        else
        {
            mix = Math.Max(0, mix - seconds / TransitionSeconds);
        }

        titleBrush.GradientStops[0].Color = Blend(BlueStart, FromHue(hue), mix);
        titleBrush.GradientStops[1].Color = Blend(BlueEnd, FromHue(hue + SecondStopHueOffset), mix);

        if (!isChroma && mix == 0)
        {
            isAnimating = false;
            CompositionTarget.Rendering -= Animate;
            clock.Stop();
        }
    }

    private static Color FromHue(double degrees)
    {
        double sector = degrees % 360 / 60;
        double rising = sector % 2;
        double x = 1 - Math.Abs(rising - 1);
        byte shade = (byte)Math.Round(x * FullChannel);
        switch ((int)sector)
        {
            case 0:
                return Color.FromRgb(FullChannel, shade, 0);
            case 1:
                return Color.FromRgb(shade, FullChannel, 0);
            case 2:
                return Color.FromRgb(0, FullChannel, shade);
            case 3:
                return Color.FromRgb(0, shade, FullChannel);
            case 4:
                return Color.FromRgb(shade, 0, FullChannel);
            default:
                return Color.FromRgb(FullChannel, 0, shade);
        }
    }

    private static Color Blend(Color from, Color to, double amount)
    {
        return Color.FromRgb(
            MixChannel(from.R, to.R, amount),
            MixChannel(from.G, to.G, amount),
            MixChannel(from.B, to.B, amount));
    }

    private static byte MixChannel(byte from, byte to, double amount)
    {
        return (byte)Math.Round(from + (to - from) * amount);
    }
}

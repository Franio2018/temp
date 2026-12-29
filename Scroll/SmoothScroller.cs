using System.Diagnostics;
using WindowsInput;

internal static class SmoothScroller
{
    public static void Run(TimeSpan timeout)
    {
        Thread.Sleep(3000); // time to move the cursor over the window

        var sim = new InputSimulator();
        sim.Mouse.MouseWheelClickSize = 1; // 1 unit instead of 120 per "click"

        var rand = new Random();
        var timer = Stopwatch.StartNew();

        while (timer.Elapsed < timeout)
        {
            Thread.Sleep(rand.Next(500, 1000));
            int clicks = 10 + rand.Next(1, 5);
            Scroll(sim, -clicks, durationMs: rand.Next(5000, 15000)); // negative = down
        }
    }

    private static void Scroll(InputSimulator sim, double clicks, int durationMs)
    {
        int total = (int)Math.Round(clicks * 120);
        int sent = 0;
        var timer = Stopwatch.StartNew();

        while (sent != total)
        {
            double t = Math.Min(1.0, timer.Elapsed.TotalMilliseconds / durationMs);
            double eased = t * t * (3 - 2 * t); // slow start, slow end

            int target = (int)Math.Round(total * eased);
            int delta = target - sent;

            if (delta != 0)
            {
                sim.Mouse.VerticalScroll(delta);
                sent = target;
            }

            Thread.Sleep(8);
        }
    }
}
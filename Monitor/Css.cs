using System.Globalization;

// Numbers for inline styles. CSS needs a dot, while Polish formatting gives a comma.
public static class Css
{
    public static string Num(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // Point on a circle, as percentages of the container; index 0 is at the top
    public static (double X, double Y) OnCircle(int index, int count, double radius)
    {
        double angle = 2 * Math.PI * index / Math.Max(1, count) - Math.PI / 2;
        return (50 + radius * Math.Cos(angle), 50 + radius * Math.Sin(angle));
    }
}

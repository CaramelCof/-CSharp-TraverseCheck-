using System.Globalization;

namespace TraverseCheck;

public static class DmsUtil
{
    public static double Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0.0;

        string t = text.Trim();
        double sign = 1.0;
        if (t.StartsWith("-") || t.StartsWith("\u2212"))
        {
            sign = -1.0;
            t = t.Substring(1);
        }
        else if (t.StartsWith("+"))
        {
            t = t.Substring(1);
        }

        string[] parts = t
            .Replace("°", " ")
            .Replace("′", " ")
            .Replace("'", " ")
            .Replace("’", " ")
            .Replace("″", " ")
            .Replace("\"", " ")
            .Replace("”", " ")
            .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        double d = parts.Length > 0 ? Math.Abs(double.Parse(parts[0], CultureInfo.InvariantCulture)) : 0.0;
        double m = parts.Length > 1 ? double.Parse(parts[1], CultureInfo.InvariantCulture) : 0.0;
        double s = parts.Length > 2 ? double.Parse(parts[2], CultureInfo.InvariantCulture) : 0.0;

        return sign * (d + m / 60.0 + s / 3600.0);
    }

    public static double Normalize180(double deg)
    {
        double x = deg % 360.0;
        if (x <= -180.0) x += 360.0;
        else if (x > 180.0) x -= 360.0;
        return x;
    }

    public static double Normalize360(double deg)
    {
        double x = deg % 360.0;
        if (x < 0.0) x += 360.0;
        return x;
    }

    public static string Format(double deg, int secondDecimals = 0)
    {
        double scale = Math.Pow(10.0, secondDecimals);
        long units = (long)Math.Round(Math.Abs(deg) * 3600.0 * scale, MidpointRounding.AwayFromZero);
        long perDegree = (long)(3600.0 * scale);
        long perMinute = (long)(60.0 * scale);

        long d = units / perDegree;
        long rem = units % perDegree;
        long m = rem / perMinute;
        rem %= perMinute;
        double s = rem / scale;

        string sign = units == 0 ? string.Empty : (deg < 0.0 ? "-" : string.Empty);
        string sText = secondDecimals == 0
            ? ((long)s).ToString("D2", CultureInfo.InvariantCulture)
            : s.ToString("F" + secondDecimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}{1}°{2}′{3}″",
            sign,
            d.ToString(CultureInfo.InvariantCulture),
            m.ToString("D2", CultureInfo.InvariantCulture),
            sText);
    }
}

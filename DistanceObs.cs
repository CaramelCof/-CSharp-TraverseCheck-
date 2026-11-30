namespace TraverseCheck;

public class DistanceObs
{
    public string From { get; }
    public string To { get; }
    public double D1 { get; }
    public double D2 { get; }
    public double D3 { get; }
    public double D4 { get; }

    public DistanceObs(string from, string to, double d1, double d2, double d3, double d4)
    {
        From = from;
        To = to;
        D1 = d1;
        D2 = d2;
        D3 = d3;
        D4 = d4;
    }

    public string Name => From + "→" + To;

    public double Mean => (D1 + D2 + D3 + D4) / 4.0;

    public double Max => Math.Max(Math.Max(D1, D2), Math.Max(D3, D4));

    public double Min => Math.Min(Math.Min(D1, D2), Math.Min(D3, D4));

    public double RelError => Mean > 0.0 ? (Max - Min) / Mean : 0.0;
}

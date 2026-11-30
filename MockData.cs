namespace TraverseCheck;

public static class MockData
{
    public static readonly string[] Points = { "J3", "A", "104", "103", "102", "101", "J1", "J2" };

    private static readonly double[] SideMeanM =
    {
        100.0195, 100.0205, 100.0215, 100.0225, 100.0235, 100.0245, 100.0255
    };

    private const string VerticalLeft = "90°00′10″";
    private const string VerticalForwardRight = "270°00′14″";
    private const string VerticalBackRight = "270°00′06″";

    public static List<HorizontalObs> BuildHorizontals()
    {
        var list = new List<HorizontalObs>();
        for (int i = 0; i < 7; i++)
        {
            double left1 = 100.0 + 10.0 * i;
            double right1 = left1 + 180.0 - 1.0 / 3600.0;
            string back = i == 0 ? "501" : Points[i - 1];
            string fore = Points[i + 1];

            list.Add(new HorizontalObs(Points[i], back, 1,
                DmsUtil.Format(left1), DmsUtil.Format(right1)));

            double left2 = left1 + 110.0;
            double right2 = left2 - 180.0;
            list.Add(new HorizontalObs(Points[i], fore, 1,
                DmsUtil.Format(left2), DmsUtil.Format(right2)));
        }

        list.Add(new HorizontalObs("J2", "J1", 1, "100°00′00″", "279°59′59″"));
        return list;
    }

    public static List<DistanceObs> BuildDistances()
    {
        var list = new List<DistanceObs>();
        for (int i = 0; i < 7; i++)
        {
            double mean = SideMeanM[i];
            list.Add(new DistanceObs(Points[i], Points[i + 1],
                Math.Round(mean - 0.0015, 4), Math.Round(mean - 0.0005, 4),
                Math.Round(mean + 0.0005, 4), Math.Round(mean + 0.0015, 4)));
        }
        return list;
    }

    public static List<Edge> BuildEdges(List<DistanceObs> distances)
    {
        var list = new List<Edge>();
        for (int i = 0; i < 7; i++)
        {
            var forward = new VerticalObs(Points[i], Points[i + 1], VerticalLeft, VerticalForwardRight);
            var back = new VerticalObs(Points[i + 1], Points[i], VerticalLeft, VerticalBackRight);
            list.Add(new Edge(Points[i], Points[i + 1], distances[i], forward, back));
        }
        return list;
    }

    public static TraverseDataset BuildDataset()
    {
        var distances = BuildDistances();
        var edges = BuildEdges(distances);
        var horizontals = BuildHorizontals();
        return new TraverseDataset("内置模拟数据", horizontals, edges);
    }

    public static List<VerticalObs> BuildVerticals(List<Edge> edges)
    {
        var list = new List<VerticalObs>();
        foreach (var e in edges)
        {
            list.Add(e.Forward);
            list.Add(e.Back);
        }
        return list;
    }
}

using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Threading;
using OxyPlot;
using mems_fx3lp.Analysis;

internal static class Program
{
    private static void Assert(bool passed)
    {
        if (!passed) throw new Exception("Capture contract failed");
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (ArgumentException) { return; }
        throw new Exception("Accepted invalid axis");
    }

    private static void Main()
    {
        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        var x = new[] { new DataPoint(0, -1), new DataPoint(1, int.MinValue) };
        var y = new[] { new DataPoint(0, 15), new DataPoint(1, int.MaxValue) };
        var z = new[] { new DataPoint(0, 0), new DataPoint(1, -24) };
        var empty = new DataPoint[0];
        Reject(() => CaptureCsv.Snapshot(empty, empty, empty));
        Reject(() => CaptureCsv.Snapshot(x, y, empty));
        Reject(() => CaptureCsv.Snapshot(x, null, z));
        foreach (var value in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity,
            int.MaxValue + 1.0, int.MinValue - 1.0, 2.5 })
            Reject(() => CaptureCsv.Snapshot(x, y, new[] { z[0], new DataPoint(1, value) }));
        foreach (var index in new[] { 0.0, 2.0, double.NaN })
            Reject(() => CaptureCsv.Snapshot(x, new[] { y[0], new DataPoint(index, 1) }, z));

        var snapshot = CaptureCsv.Snapshot(x, y, z);
        Assert(snapshot.Count == 2);
        x[0] = new DataPoint(0, 999);
        var file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".csv");
        snapshot.SaveNew(file);
        try
        {
            var expected = new[] { "sample,x_counts,y_counts,z_counts", "0,-1,15,0",
                "1,-2147483648,2147483647,-24" };
            Assert(File.ReadAllLines(file).SequenceEqual(expected));
            try { CaptureCsv.Snapshot(x, y, z).SaveNew(file); throw new Exception("Overwrote capture"); }
            catch (IOException) { }
            Assert(File.ReadAllLines(file).SequenceEqual(expected));
        }
        finally { File.Delete(file); }
        Console.WriteLine("PASS: immutable XYZ snapshot, signed CSV, malformed axes and exclusive creation.");
    }
}

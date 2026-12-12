using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using OxyPlot;

namespace mems_fx3lp.Analysis
{
    public sealed class CaptureCsv
    {
        private readonly int[,] counts;

        private CaptureCsv(int samples)
        {
            counts = new int[samples, 3];
        }

        public int Count { get { return counts.GetLength(0); } }

        // Call while the three plots are held stable. Retain no mutable series.
        public static CaptureCsv Snapshot(IList<DataPoint> x, IList<DataPoint> y, IList<DataPoint> z)
        {
            if (x == null || y == null || z == null || x.Count == 0 ||
                x.Count != y.Count || x.Count != z.Count)
                throw new ArgumentException("Capture three equally sized, nonempty axes first.");

            var result = new CaptureCsv(x.Count);
            var axes = new[] { x, y, z };
            for (int i = 0; i < x.Count; ++i)
            {
                for (int axis = 0; axis < axes.Length; ++axis)
                {
                    var point = axes[axis][i];
                    if (point.X != i || point.Y < int.MinValue || point.Y > int.MaxValue ||
                        point.Y != Math.Truncate(point.Y))
                        throw new ArgumentException("Expected consecutive sample indices and signed integer counts.");
                    result.counts[i, axis] = (int)point.Y;
                }
            }
            return result;
        }

        public void SaveNew(string path)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
            {
                writer.WriteLine("sample,x_counts,y_counts,z_counts");
                for (int i = 0; i < Count; ++i)
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}",
                        i, counts[i, 0], counts[i, 1], counts[i, 2]));
            }
        }
    }
}

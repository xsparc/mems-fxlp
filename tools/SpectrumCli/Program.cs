using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using mems_fx3lp.Analysis;

internal static class Program
{
    private const int MaximumInputBytes = 16 * 1024 * 1024;

    private static int Main(string[] args)
    {
        if (args.Length != 2)
        {
            Console.Error.WriteLine("Usage: SpectrumCli <samples.csv> <new-spectrum.csv>");
            return 2;
        }
        try
        {
            string output = Path.GetFullPath(args[1]);
            if (File.Exists(output) || Directory.Exists(output))
                throw new IOException("Output already exists; choose a new file.");
            var samples = new List<double>();
            using (var stream = new FileStream(args[0], FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length > MaximumInputBytes)
                    throw new ArgumentException("Input exceeds the 16 MiB limit.");
                using (var reader = new StreamReader(stream, new UTF8Encoding(false, true), true))
                {
                    string line;
                    int lineNumber = 0;
                    while ((line = reader.ReadLine()) != null)
                    {
                        lineNumber++;
                        if (lineNumber == 1 && line.Trim() == "sample") continue;
                        double value;
                        if (!double.TryParse(line, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
                            double.IsNaN(value) || double.IsInfinity(value))
                            throw new ArgumentException("Expected one finite number at line " + lineNumber + ".");
                        if (samples.Count == AmplitudeSpectrum.MaximumSamples)
                            throw new ArgumentException("Input exceeds 262144 samples.");
                        samples.Add(value);
                    }
                }
            }
            var spectrum = AmplitudeSpectrum.Calculate(samples);
            var csv = new StringBuilder("cycles_per_sample,amplitude\n");
            foreach (var bin in spectrum)
                csv.Append(bin.CyclesPerSample.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                    .Append(bin.Amplitude.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
            byte[] bytes = Encoding.UTF8.GetBytes(csv.ToString());
            string temporary = Path.Combine(Path.GetDirectoryName(output), ".spectrum-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                File.Move(temporary, output); // .NET Framework Move refuses an existing destination.
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
            Console.WriteLine("Wrote " + spectrum.Count + " bins from " + samples.Count + " samples.");
            return 0;
        }
        catch (Exception error)
        {
            if (!(error is ArgumentException || error is IOException || error is UnauthorizedAccessException)) throw;
            Console.Error.WriteLine(error.Message);
            return 2;
        }
    }
}

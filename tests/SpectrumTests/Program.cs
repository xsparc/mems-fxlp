using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using mems_fx3lp.Analysis;

internal static class Program
{
    private static int assertions;

    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }

    private static void Near(double actual, double expected, string message)
    {
        Check(Math.Abs(actual - expected) < 1e-10, message + ": " + actual + " != " + expected);
    }

    private static void Reject(double[] samples)
    {
        try { AmplitudeSpectrum.Calculate(samples); }
        catch (ArgumentException) { assertions++; return; }
        throw new Exception("Invalid samples accepted.");
    }

    private static int Run(string cli, string input, string output)
    {
        var start = new ProcessStartInfo(cli, "\"" + input + "\" \"" + output + "\"")
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        using (var process = Process.Start(start))
        {
            if (!process.WaitForExit(30000)) { process.Kill(); throw new Exception("CLI timed out."); }
            string error = process.StandardError.ReadToEnd();
            string outputText = process.StandardOutput.ReadToEnd().Trim();
            if (outputText.Length > 0) Console.WriteLine(outputText);
            Check(process.ExitCode == 0 || error.Length > 0, "Failure must explain the error.");
            return process.ExitCode;
        }
    }

    private static int Main(string[] args)
    {
        try
        {
            var even = Enumerable.Range(0, 64).Select(i => 3 + 12.5 * Math.Sin(2 * Math.PI * 5 * i / 64)).ToArray();
            var original = even.ToArray();
            var spectrum = AmplitudeSpectrum.Calculate(even);
            Check(spectrum.Count == 33, "Even one-sided bin count.");
            Near(spectrum[0].Amplitude, 3, "DC scaling");
            Near(spectrum[5].Amplitude, 12.5, "Sine amplitude");
            Near(spectrum[5].CyclesPerSample, 5.0 / 64, "Frequency grid");
            Check(even.SequenceEqual(original), "Input remains unchanged.");
            var nyquist = AmplitudeSpectrum.Calculate(Enumerable.Range(0, 64).Select(i => i % 2 == 0 ? 4.0 : -4.0).ToArray());
            Near(nyquist[32].Amplitude, 4, "Nyquist must not double");
            var odd = AmplitudeSpectrum.Calculate(Enumerable.Range(0, 63).Select(i => 8.25 * Math.Cos(2 * Math.PI * 7 * i / 63)).ToArray());
            Near(odd[7].Amplitude, 8.25, "Odd-length amplitude");
            Check(odd.Count == 32, "Odd one-sided bin count.");

            // Independent direct DFT oracle, including odd terminal bin and non-power-of-two lengths.
            foreach (int length in new[] { 2, 3, 7, 9, 30, 64 })
            {
                var samples = Enumerable.Range(0, length).Select(i => Math.Sin(i * 1.3) + i % 3 - 0.75).ToArray();
                var actual = AmplitudeSpectrum.Calculate(samples);
                for (int k = 0; k <= length / 2; k++)
                {
                    double real = 0, imaginary = 0;
                    for (int i = 0; i < length; i++)
                    {
                        double angle = 2 * Math.PI * k * i / length;
                        real += samples[i] * Math.Cos(angle);
                        imaginary -= samples[i] * Math.Sin(angle);
                    }
                    double expected = Math.Sqrt(real * real + imaginary * imaginary) / length;
                    if (k != 0 && !(length % 2 == 0 && k == length / 2)) expected *= 2;
                    Near(actual[k].Amplitude, expected, "Direct DFT amplitude");
                    Near(actual[k].CyclesPerSample, (double)k / length, "Direct DFT frequency");
                }
            }
            Reject(null); Reject(new double[0]); Reject(new[] { 1.0 });
            Reject(new[] { 0.0, double.NaN }); Reject(new[] { double.PositiveInfinity, 0.0 });
            Reject(new[] { double.MaxValue, double.MaxValue, -double.MaxValue, -double.MaxValue });
            Reject(new double[AmplitudeSpectrum.MaximumSamples + 1]);
            var zeros = AmplitudeSpectrum.Calculate(new double[AmplitudeSpectrum.MaximumSamples]);
            Check(zeros.Count == AmplitudeSpectrum.MaximumSamples / 2 + 1, "Maximum supported length.");
            Near(zeros[zeros.Count - 1].Amplitude, 0, "Zero input.");

            string directory = Path.Combine(Path.GetTempPath(), "mems-spectrum-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                string input = Path.Combine(directory, "input.csv"), output = Path.Combine(directory, "output.csv");
                File.WriteAllText(input, "sample\n" + string.Join("\n", even.Select(v => v.ToString("R", CultureInfo.InvariantCulture))));
                byte[] before = File.ReadAllBytes(input);
                Check(Run(args[0], input, output) == 0, "CLI succeeds.");
                var rows = File.ReadAllLines(output);
                Check(rows.Length == 34 && rows[0] == "cycles_per_sample,amplitude", "CSV contract.");
                Near(double.Parse(rows[6].Split(',')[1], CultureInfo.InvariantCulture), 12.5, "CLI peak amplitude.");
                byte[] result = File.ReadAllBytes(output);
                Check(Run(args[0], input, output) == 2, "CLI refuses overwrite.");
                Check(result.SequenceEqual(File.ReadAllBytes(output)), "Existing output preserved.");
                Check(before.SequenceEqual(File.ReadAllBytes(input)), "Input preserved.");
                foreach (string invalid in new[] { "", "1", "sample\n1\nNaN", "1,2\n3,4", "1\n\n2", "1\nInfinity", "1\nbad" })
                {
                    File.WriteAllText(input, invalid);
                    string missing = Path.Combine(directory, "invalid.csv");
                    Check(Run(args[0], input, missing) == 2, "CLI rejects invalid input.");
                    Check(!File.Exists(missing), "Failed input produces no output.");
                }
                Check(Run(args[0], output, output) == 2, "Same input/output refused.");
                using (var file = File.Create(input)) file.SetLength(16 * 1024 * 1024 + 1);
                Check(Run(args[0], input, Path.Combine(directory, "large.csv")) == 2, "Byte bound.");
                File.WriteAllText(input, string.Concat(Enumerable.Repeat("0\n", AmplitudeSpectrum.MaximumSamples + 1)));
                Check(Run(args[0], input, Path.Combine(directory, "many.csv")) == 2, "Sample count bound.");
                Check(!File.Exists(Path.Combine(directory, "many.csv")), "Oversized sample count produces no output.");
                Check(Run(args[0], Path.Combine(directory, "missing.csv"), Path.Combine(directory, "absent.csv")) == 2, "Missing input.");
                Check(Directory.GetFiles(directory, ".spectrum-*").Length == 0, "No temporary files left.");
            }
            finally { Directory.Delete(directory, true); }
            Console.WriteLine("PASS: " + assertions + " spectrum and CLI assertions.");
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}

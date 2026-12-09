using System;
using System.Collections.Generic;
using System.Numerics;
using MathNet.Numerics.IntegralTransforms;

namespace mems_fx3lp.Analysis
{
    public sealed class SpectrumBin
    {
        public double CyclesPerSample { get; private set; }
        public double Amplitude { get; private set; }

        internal SpectrumBin(double frequency, double amplitude)
        {
            CyclesPerSample = frequency;
            Amplitude = amplitude;
        }
    }

    /// <summary>Single-sided rectangular-window amplitude spectrum in input units.</summary>
    public static class AmplitudeSpectrum
    {
        public const int MaximumSamples = 262144;

        public static IReadOnlyList<SpectrumBin> Calculate(IReadOnlyList<double> samples)
        {
            if (samples == null) throw new ArgumentNullException("samples");
            int count = samples.Count;
            if (count < 2 || count > MaximumSamples)
                throw new ArgumentException("A spectrum requires 2 through 262144 samples.", "samples");

            var transformed = new Complex[count];
            for (int i = 0; i < count; i++)
            {
                double value = samples[i];
                if (double.IsNaN(value) || double.IsInfinity(value))
                    throw new ArgumentException("Samples must be finite numbers.", "samples");
                transformed[i] = new Complex(value / count, 0);
            }
            // Preserve measured length: arbitrary padding changes the bin grid.
            Fourier.Forward(transformed, FourierOptions.NoScaling);
            var result = new List<SpectrumBin>(count / 2 + 1);
            for (int bin = 0; bin <= count / 2; bin++)
            {
                bool endpoint = bin == 0 || (count % 2 == 0 && bin == count / 2);
                double amplitude = transformed[bin].Magnitude * (endpoint ? 1 : 2);
                if (double.IsNaN(amplitude) || double.IsInfinity(amplitude))
                    throw new ArgumentException("Sample magnitudes exceed the numerical range.", "samples");
                result.Add(new SpectrumBin((double)bin / count, amplitude));
            }
            return result.AsReadOnly();
        }
    }
}

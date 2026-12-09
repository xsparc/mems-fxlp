# Captured-sample amplitude spectrum

The DUT plot's FFT button calculates a single-sided amplitude spectrum of the
selected captured axis. Select an axis and collect at least two samples first.
The calculation uses every sample without adding padding, leaves the capture
unchanged, and retains the previous spectrum when validation fails.

For N samples, bin k is at k/N **cycles per sample**. DC and, for even N, the
Nyquist bin use |FFT|/N; other positive-frequency bins use 2|FFT|/N. The plot
therefore reports sinusoid amplitude in the input's raw counts. It does not
claim calibrated acceleration or Hz: the application has no measured sample
timing. Converting frequency to Hz requires a separately established uniform
sample rate. Irregularly timed or missing samples invalidate that conversion.

This is a rectangular window. A tone exactly on a bin has the stated amplitude;
other tones leak across bins. There is no detrending, window correction, power
spectral density, or spectral peak interpolation. DC remains visible.

## Build and verify on Windows

Install Visual Studio or its Build Tools with the .NET desktop development
workload, then run from the repository:

```powershell
./scripts/verify.ps1 -Configuration Debug
./scripts/verify.ps1 -Configuration Release
```

The script restores the exact versions in `packages.config`, including the
Microsoft .NET Framework 4.5.2 reference assemblies, builds the entire WPF/XAML
application, and builds and executes tests against that application assembly.
No machine-wide 4.5.2 targeting-pack installation is required. Existing vendor
DLLs are preserved. The application still targets .NET Framework 4.5.2; this is
not a framework migration or dependency-security qualification.

New console projects treat compiler warnings as errors. The original WPF
project retains its configured warning level and existing unrelated unused-field
and unused-local warnings. No formatter or separate static analyzer was
previously configured. Both configurations run in GitHub Actions.

## Offline CSV workflow

```powershell
./tools/SpectrumCli/bin/Release/SpectrumCli.exe ./examples/samples.csv ./spectrum.csv
```

Input is UTF-8 with one invariant-culture finite number per line, optionally
starting with `sample`. Blank rows, multiple columns and non-finite numbers are
errors. Limits are 16 MiB and 2–262144 samples. Output columns are
`cycles_per_sample,amplitude`; the example has DC amplitude 3 and amplitude 2 at
0.25 cycles/sample. Exit 0 means success; exit 2 reports invalid input or an I/O
failure. The CLI never connects to a device.

Output must be a new path. Calculation and a synced temporary CSV finish before
the file is moved to the destination without replacement. Use an existing,
trusted parent directory. A process crash may leave a `.spectrum-*.tmp` file;
there is no claim of directory-level crash durability. Existing output and
input files are never rewritten.

Tests cover independent direct DFT comparisons, coherent odd/even tones, DC,
Nyquist, zero and maximum-length captures, invalid inputs, and actual CLI
processes including overwrite refusal and byte bounds. Host tests do not
qualify USB enumeration, sensor acquisition, physical timing, or WPF interaction
with a connected board.

# Spectrum delivery evidence

Baseline: `7a600257b3c7447abd717d97b457ffac6c6b75cd` on `master`.
No open PR or issue required reconciliation; no CI or test suite existed.
The baseline full build failed with MSB3644 (missing .NET Framework 4.5.2
reference assemblies). A pinned reference-assembly package restores the
complete WPF/XAML build without retargeting the application.

The delivered calculation is used directly by the DUT plot and by the CLI.
Tests reference the actual application assembly, compare against an independent
direct DFT, and execute the CLI as a separate process. Debug and Release build
the full app; the tests and CLI compile with warnings as errors. The original
project retains six unrelated compiler warnings about unused or unassigned
fields/locals; they are not suppressed. Bundled vendor-library hashes are
checked before and after verification.

Run `./scripts/verify.ps1 -Configuration Debug` and the same with `Release`.
Both passed locally, including 180 numerical/process assertions per run.
`git diff --check` and a review of public documentation, scope, and source
references also passed. No formatter, separate analyzer, or repository-specific
OpenSteward gate existed. This direction/evidence pair records the governance
review; the installed plugin's own registry is not certification of this repo.
Hosted results are attached to the draft PR.

The example CSV produces five bins, DC amplitude 3 and amplitude 2 at 0.25
cycles/sample. No app window, USB device or sensor was opened by verification.
The offline path is verified; WPF acquisition and physical calibration remain
separate hardware work. No deployment, release or dependency migration occurs.

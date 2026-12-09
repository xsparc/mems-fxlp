# mems-fxlp
Application software for ADI Mems.

## Dependencies
List of packages installed via Nuget can be found on "packages.config".

## Build and analyze a capture

See [spectrum analysis and verification](docs/spectrum.md) for the Windows build,
the corrected DUT amplitude plot, and an offline CSV workflow that needs no board:

```powershell
./scripts/verify.ps1 -Configuration Release
./tools/SpectrumCli/bin/Release/SpectrumCli.exe ./examples/samples.csv ./spectrum.csv
```

The offline result uses cycles per sample and raw input units. Physical sensor
timing and acceleration calibration require separate hardware qualification.

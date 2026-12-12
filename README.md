# mems-fxlp
Application software for ADI Mems.

## Dependencies
List of packages installed via Nuget can be found on "packages.config".

## Export plotted accelerometer samples

Use **Populate** or the timed **Plot** control to collect XYZ points.
Choose **Save XYZ** and a new CSV name. The snapshot is taken before the
dialog opens, so later samples and clears cannot change its contents. Empty
plots, mismatched axes and existing paths are rejected. If writing fails,
discard any incomplete new file and retry with another name.

```csv
sample,x_counts,y_counts,z_counts
0,-1,15,0
1,2,8,-24
```

The first column is a zero-based plot index. The other columns contain raw
signed counts. No uniform hardware sample rate or acceleration calibration is
implied. The one-shot **Capture** text display is independent of the plot.

Use Visual Studio with .NET desktop tools and run
`./scripts/verify-capture.ps1 -Configuration Release` to restore the .NET
Framework 4.5.2 reference assemblies, build WPF and run the hardware-free
OxyPlot snapshot and CSV regressions. Repeat with Debug.

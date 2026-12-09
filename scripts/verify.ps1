param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [string]$MSBuildPath
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
if (-not $MSBuildPath) {
    $locator = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    if (-not (Test-Path -LiteralPath $locator)) { throw 'Visual Studio Build Tools with the .NET desktop workload is required.' }
    $MSBuildPath = & $locator -latest -prerelease -products '*' -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
}
if (-not $MSBuildPath -or -not (Test-Path -LiteralPath $MSBuildPath)) { throw 'MSBuild was not found.' }
$libraryHashes = @(Get-ChildItem (Join-Path $repository 'Libraries') -File | Get-FileHash | ForEach-Object { $_.Hash })
& $MSBuildPath (Join-Path $repository 'mems-fx3lp.csproj') /restore /t:Rebuild /nologo /verbosity:minimal "/p:Configuration=$Configuration" /p:RestorePackagesConfig=true "/p:RestoreRepositoryPath=$repository/packages"
if ($LASTEXITCODE -ne 0) { throw 'WPF restore/build failed.' }
foreach ($project in @('tools/SpectrumCli/SpectrumCli.csproj', 'tests/SpectrumTests/SpectrumTests.csproj')) {
    & $MSBuildPath (Join-Path $repository $project) /t:Rebuild /nologo /verbosity:minimal "/p:Configuration=$Configuration" /p:BuildProjectReferences=false
    if ($LASTEXITCODE -ne 0) { throw "Build failed: $project" }
}
$cli = Join-Path $repository "tools/SpectrumCli/bin/$Configuration/SpectrumCli.exe"
& (Join-Path $repository "tests/SpectrumTests/bin/$Configuration/SpectrumTests.exe") $cli
if ($LASTEXITCODE -ne 0) { throw 'Spectrum verification failed.' }
$after = @(Get-ChildItem (Join-Path $repository 'Libraries') -File | Get-FileHash | ForEach-Object { $_.Hash })
if (Compare-Object $libraryHashes $after) { throw 'Bundled vendor libraries changed during verification.' }
Write-Output "PASS: $Configuration WPF build, spectrum/CLI verification, vendor-library preservation."

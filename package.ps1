# Builds the plugin and packs it into a zip laid out for the SPT root folder.
# Usage: .\package.ps1 [-GameDir "C:\path\to\SPT"]  (not needed if GameDir.user.props exists)
param([string]$GameDir)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$name = 'sirhroflstomp-Choose2Extract'

# The csproj and the [BepInPlugin] attribute must carry the same version
$csprojVersion = ([xml](Get-Content Choose2Extract.csproj)).Project.PropertyGroup.Version |
    Where-Object { $_ } | Select-Object -First 1
$pluginVersion = [regex]::Match((Get-Content Plugin.cs -Raw), 'BepInPlugin\([^,]+,[^,]+,\s*"([^"]+)"').Groups[1].Value
if ($csprojVersion -ne $pluginVersion) {
    throw "Version mismatch: Choose2Extract.csproj has $csprojVersion, Plugin.cs has $pluginVersion"
}

if ($GameDir) {
    dotnet build -c Release "-p:GameDir=$GameDir"
} else {
    dotnet build -c Release
}
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

$stage = Join-Path $PSScriptRoot 'dist\stage'
$modDir = Join-Path $stage "BepInEx\plugins\$name"
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Path $modDir -Force | Out-Null

Copy-Item "bin\Release\$name.dll" $modDir
Copy-Item LICENSE $modDir

$dllVersion = (Get-Item "$modDir\$name.dll").VersionInfo.FileVersion
if ($dllVersion -ne "$csprojVersion.0") {
    throw "Built DLL has version $dllVersion, expected $csprojVersion.0"
}

$archive = Join-Path $PSScriptRoot "dist\$name-$csprojVersion-SPT5.0.zip"
Remove-Item $archive -ErrorAction SilentlyContinue
tar -a -c -f $archive -C $stage BepInEx

if ($LASTEXITCODE -ne 0) { throw 'Packing failed' }

# Everything in the zip must sit under BepInEx/plugins/<mod name>/
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    $files = @($zip.Entries.FullName | Where-Object { -not $_.EndsWith('/') })
} finally {
    $zip.Dispose()
}
$wrong = @($files | Where-Object { -not $_.StartsWith("BepInEx/plugins/$name/") })
if ($wrong -or $files -notcontains "BepInEx/plugins/$name/$name.dll") {
    throw "Bad archive layout: $($files -join ', ')"
}

Write-Host "Created $archive"

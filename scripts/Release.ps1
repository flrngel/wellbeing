#requires -Version 7.0
<#
.SYNOPSIS
Build and verify the local Windows release. Does not publish or push anything.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'Run on a Windows x64 desktop.' }
$repo = Split-Path $PSScriptRoot
Push-Location $repo
try {
    $version = ([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.VersionPrefix
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VersionPrefix must have three numeric components.' }
    $dotnet = if (Test-Path .tools/dotnet/dotnet.exe) { (Resolve-Path .tools/dotnet/dotnet.exe).Path } else { (Get-Command dotnet.exe).Source }
    $root = Split-Path $dotnet
    function Invoke-DotNetBuildStep {
        & $dotnet @args
        if ($LASTEXITCODE -ne 0) { throw "dotnet $args failed with code $LASTEXITCODE" }
    }

    Invoke-DotNetBuildStep build Wellbeing.slnx -c Release --disable-build-servers
    Invoke-DotNetBuildStep run --no-build -c Release --project tests/Wellbeing.Tests
    Invoke-DotNetBuildStep run --no-build -c Release --project tests/Wellbeing.DesktopTests -- --background

    $workDir = Join-Path $repo ('artifacts/work/' + [guid]::NewGuid().ToString('N'))
    $payload = Join-Path $workDir 'payload'
    $stage = Join-Path $workDir 'packages'
    $target = Join-Path $repo "artifacts/release/$version"
    $null = [IO.Directory]::CreateDirectory($stage)
    # Compress the downloads, keeping bundled assemblies memory-mappable when the tray starts.
    Invoke-DotNetBuildStep publish src/Wellbeing/Wellbeing.csproj -c Release -r win-x64 --self-contained true -o $payload `
        --disable-build-servers '-p:PublishSingleFile=true' '-p:IncludeNativeLibrariesForSelfExtract=true' `
        '-p:EnableCompressionInSingleFile=false' '-p:DebugType=None' '-p:DebugSymbols=false'

    $app = Get-Item (Join-Path $payload 'Wellbeing.exe')
    if ($app.VersionInfo.FileVersion -ne "$version.0") { throw "Mismatched app version: $($app.VersionInfo.FileVersion)" }
    if ((Get-ChildItem $payload -File -Recurse).Count -ne 1) { throw 'Expected a single self-contained executable.' }
    Copy-Item -LiteralPath (Join-Path $root LICENSE.txt) -Destination (Join-Path $payload 'DOTNET-LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $root ThirdPartyNotices.txt) -Destination (Join-Path $payload 'DOTNET-NOTICES.txt')
    Copy-Item -LiteralPath docs/Guide.md -Destination (Join-Path $payload 'Guide.md')
    $zip = Join-Path $stage "Wellbeing-$version-win-x64-portable.zip"
    [IO.Compression.ZipFile]::CreateFromDirectory($payload, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
    & "$PSScriptRoot/Build-Installer.ps1" -SourceDir $payload -OutputDir $stage -Version $version

    $files = @(Get-ChildItem $stage -File | Sort-Object Name)
    if ($files.Count -ne 2) { throw 'Expected two release assets before checksums.' }
    $lines = foreach ($file in $files) {
        '{0}  {1}' -f (Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $file.Name
    }
    $lines | Set-Content -LiteralPath (Join-Path $stage 'SHA256SUMS.txt') -Encoding ascii
    $null = [IO.Directory]::CreateDirectory($target)
    foreach ($asset in Get-ChildItem -LiteralPath $stage -File) {
        [IO.File]::Move($asset.FullName, (Join-Path $target $asset.Name), $true)
    }
    Write-Output "Release files in $target"
    $lines
} finally {
    if ($workDir -and [IO.Directory]::Exists($workDir)) {
        $verified = (Get-Item -LiteralPath $workDir).FullName
        if ([IO.Path]::GetDirectoryName($verified) -eq (Join-Path $repo 'artifacts\work')) {
            Remove-Item -LiteralPath $verified -Recurse -Force
        }
    }
    Pop-Location
}

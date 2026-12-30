#requires -Version 7.0
<#
.SYNOPSIS
Packages a self-contained win-x64 publish directory as a current-user Windows installer.
.EXAMPLE
pwsh -File scripts/Build-Installer.ps1 -SourceDir artifacts/publish/win-x64 -OutputDir artifacts/release -Version 1.0.0
.NOTES
Requires Windows, PowerShell 7, and the application icon in src/Wellbeing/Assets.
The first build downloads the official Inno Setup 6.7.4 release into .tools/installer.
For offline builds, place innosetup-6.7.4.exe in that directory before building.
The builder verifies the SHA-256 below and runs the compiler in portable mode.
Upstream release: https://github.com/jrsoftware/issrc/releases/tag/is-6_7_4
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SourceDir,
    [Parameter(Mandatory)][string]$OutputDir,
    [Parameter(Mandatory)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot
$source = (Get-Item -LiteralPath $SourceDir).FullName
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir)
$cache = Join-Path $repo '.tools/installer'
$work = Join-Path $cache ([guid]::NewGuid().ToString('N'))
$artifact = "Wellbeing-$Version-win-x64-setup.exe"

if (-not $IsWindows) { throw 'Building the installer requires Windows.' }
if (($Version.Split('.') | Where-Object { [long]$_ -gt 65535 }).Count) { throw 'Version components must fit in 16 bits.' }
foreach ($path in @($output, $cache)) {
    $relative = [IO.Path]::GetRelativePath($source, $path)
    if ($relative -ne '..' -and -not $relative.StartsWith('..\') -and -not [IO.Path]::IsPathRooted($relative)) {
        throw 'Choose an output directory and compiler cache outside the publish directory.'
    }
}
$file = [IO.File]::OpenRead((Join-Path $source 'Wellbeing.exe'))
try {
    $pe = [Reflection.PortableExecutable.PEReader]::new($file)
    try {
        if ($pe.PEHeaders.CoffHeader.Machine -ne 'Amd64') { throw 'Wellbeing.exe must be a Windows x64 executable.' }
    } finally { $pe.Dispose() }
} finally { $file.Dispose() }

$toolName = 'innosetup-6.7.4.exe'
$expectedHash = 'A549929319F9120716677C685535CA4671E4B937B5FDC87E2585F32D8EB30E8C'
$toolUrl = "https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/$toolName"
$archive = Join-Path $cache $toolName
$compiler = Join-Path $work 'compiler'
$manifest = Join-Path $work 'wellbeing-files.list'
$null = [IO.Directory]::CreateDirectory($work)
try {
    if (-not (Test-Path -LiteralPath $archive)) {
        $download = Join-Path $work $toolName
        Invoke-WebRequest $toolUrl -OutFile $download
        if ((Get-FileHash -LiteralPath $download).Hash -ne $expectedHash) { throw 'Compiler download failed its SHA-256 check.' }
        try { [IO.File]::Move($download, $archive) }
        catch [IO.IOException] { if (-not (Test-Path -LiteralPath $archive)) { throw } }
    }
    if ((Get-FileHash -LiteralPath $archive).Hash -ne $expectedHash) {
        throw "Invalid compiler cache. Remove '$archive' and run the build again."
    }
    $bootstrap = Start-Process -FilePath $archive -WindowStyle Hidden -Wait -PassThru -ArgumentList @(
        '/PORTABLE=1', '/CURRENTUSER', '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/NOICONS', '/TASKS=""', ('/DIR="{0}"' -f $compiler)
    )
    if ($bootstrap.ExitCode -ne 0) { throw "Portable Inno Setup bootstrap failed with exit code $($bootstrap.ExitCode)." }

    $entries = foreach ($item in Get-ChildItem -LiteralPath $source -Force -Recurse) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Reparse points cannot be packaged: $item" }
        if ($item.PSIsContainer) { continue }
        $relative = [IO.Path]::GetRelativePath($source, $item.FullName)
        if ($relative -match '^(unins\d{3}\.[^\\]+|wellbeing-files\.list)$') { throw "Reserved payload name: $relative" }
        '{0}{1}{2}' -f (Get-FileHash -LiteralPath $item.FullName).Hash, [char]9, $relative
    }
    $entries | Set-Content -LiteralPath $manifest -Encoding utf8BOM

    $icon = Join-Path $repo 'src/Wellbeing/Assets/Wellbeing.ico'
    $script = Join-Path $repo 'installer/Wellbeing.iss'
    & (Join-Path $compiler 'ISCC.exe') '/Qp' "/DAppVersion=$Version" "/DAppIcon=$icon" "/DPayloadDir=$source" "/DManifest=$manifest" "/O$work" $script
    if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed with exit code $LASTEXITCODE." }
    $null = [IO.Directory]::CreateDirectory($output)
    $dest = Join-Path $output $artifact
    [IO.File]::Move((Join-Path $work $artifact), $dest, $true)
    Write-Output $dest
} finally {
    $resolvedWork = (Get-Item -LiteralPath $work).FullName
    if ([IO.Path]::GetDirectoryName($resolvedWork) -eq [IO.Path]::GetFullPath($cache)) {
        Remove-Item -LiteralPath $resolvedWork -Recurse -Force
    }
}

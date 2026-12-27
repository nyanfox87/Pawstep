# Called by Build.ps1 after the portable binary, cursors and models pass their tests.
param([string]$MakeNSIS)
$ErrorActionPreference = 'Stop'
if (-not $MakeNSIS) {
    $cmd = Get-Command makensis.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($cmd) { $MakeNSIS = $cmd.Source }
    else {
        $MakeNSIS = @("${env:ProgramFiles(x86)}\NSIS\makensis.exe","$env:ProgramFiles\NSIS\makensis.exe") |
            Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
    }
}
if (-not $MakeNSIS) { throw 'Install NSIS 3 or pass -MakeNSIS with the full path to makensis.exe.' }
$compiler = (Resolve-Path -LiteralPath $MakeNSIS).Path
Push-Location -LiteralPath (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
try {
    $version = [Reflection.AssemblyName]::GetAssemblyName((Resolve-Path 'dist\Pawstep-Portable.exe').Path).Version.ToString(3)
    # Generate both directions from one list. Ignore stale files from older builds.
    $keys = Get-Content -LiteralPath 'build\ModelKeys.txt' -Encoding UTF8
    foreach ($key in $keys) {
        if ($key -cnotmatch '^[A-Za-z][A-Za-z0-9_-]*$') { throw "Invalid model key $key" }
    }
    $files = [ordered]@{
        Cursors = @('Dot.cur') + @($keys | ForEach-Object { "$_.cur"; "$_.ani" })
        Models = @($keys | ForEach-Object { "$_.glb" })
    }
    $install = @('!macro InstallAssets')
    $remove = @('!macro RemoveAssets')
    foreach ($dir in $files.Keys) {
        $install += '  SetOutPath "$INSTDIR\' + $dir + '"'
        foreach ($file in $files[$dir]) {
            $relative = "$dir\$file"
            if (-not (Test-Path -LiteralPath $relative -PathType Leaf)) { throw "Missing $relative" }
            $install += '  File "..\..\' + $relative + '"'
            $remove += '  Delete "$INSTDIR\' + $relative + '"'
        }
        $remove += '  RMDir "$INSTDIR\' + $dir + '"'
    }
    $macros = $install + '!macroend' + $remove + '!macroend'
    [IO.File]::WriteAllLines((Join-Path $PWD.Path 'build\Assets.nsh'),[string[]]$macros,[Text.UTF8Encoding]::new($true))
    & $compiler /V2 /WX /INPUTCHARSET UTF8 "/DVERSION=$version" (Join-Path $PSScriptRoot 'Pawstep.nsi')
    if ($LASTEXITCODE -ne 0) { throw "NSIS failed ($LASTEXITCODE)" }
    $sums = foreach ($name in @('Pawstep-Portable.exe','Pawstep-Setup.exe')) {
        $hash = (Get-FileHash -LiteralPath (Join-Path 'dist' $name) -Algorithm SHA256).Hash
        $hash.ToLowerInvariant() + '  ' + $name
    }
    Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Value $sums -Encoding Ascii
    Write-Output 'Release files are in dist.'
} finally { Pop-Location }

# Rebuild the app and pointer files locally. No downloads or changes to cursor settings.
param([switch]$Smoke, [switch]$Setup, [string]$MakeNSIS)
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    $csc = Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$tempBuild = Join-Path ([System.IO.Path]::GetTempPath()) ('Pawstep-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tempBuild | Out-Null
function Invoke-BuildStep {
    param($File, [string[]]$Parameters)
    & $File @Parameters
    if ($LASTEXITCODE -ne 0) { throw "Build or test failed ($LASTEXITCODE) $File" }
}
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $flags = @('/nologo','/nowarn:0649','/codepage:65001','/optimize+','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
    $assets = Join-Path $tempBuild 'MakeAssets.exe'
    $curTest = Join-Path $tempBuild 'CheckCursors.exe'
    $motionTest = Join-Path $tempBuild 'CheckMotion.exe'
    $exporter = Join-Path $tempBuild 'ExportModels.exe'
    New-Item -ItemType Directory -Path 'build','dist' -Force | Out-Null
    $dot = '/resource:Cursors\Dot.cur,Pawstep.Dot.cur'
    $model = @(Get-ChildItem -Path 'src\Rendering\*.cs','src\Models\*.cs','src\Motion\*.cs' -File |
        Sort-Object FullName | ForEach-Object { $_.FullName })
    Invoke-BuildStep $csc ($flags + @("/out:$assets",'src\Assets\Kitten.cs','src\Assets\Assets.cs') + $model)
    Invoke-BuildStep $assets
    Invoke-BuildStep $csc ($flags + @('/r:System.Web.Extensions.dll',"/out:$exporter",'src\Export\ExportModels.cs','src\Export\PrimitiveMesh.cs') + $model)
    Invoke-BuildStep $exporter
    Invoke-BuildStep $csc ($flags + @("/out:$curTest",$dot,'src\Desktop\DotLauncher.cs','src\Tests\CheckCursors.cs') + $model)
    Invoke-BuildStep $curTest
    $desktop = @(Get-ChildItem -Path 'src\Desktop\*.cs' -File | Sort-Object FullName | ForEach-Object { $_.FullName })
    $app = @('/win32icon:build\Pawstep.ico',$dot,'/resource:LICENSE,Pawstep.LICENSE') + $desktop + $model
    Invoke-BuildStep $csc ($flags + @('/target:winexe','/out:dist\Pawstep-Portable.exe') + $app)
    Invoke-BuildStep $csc ($flags + @("/out:$motionTest",'/main:Pawstep.CheckMotion','src\Tests\CheckMotion.cs') + $app)
    if ($Smoke) { Invoke-BuildStep $motionTest @('smoke') }
    else { Invoke-BuildStep $motionTest }
    if ($Setup) {
        $artwork = Join-Path $tempBuild 'Artwork.exe'
        Invoke-BuildStep $csc ($flags + @("/out:$artwork",'src\Installer\Artwork.cs') + $model)
        Invoke-BuildStep $artwork
        & (Join-Path $PSScriptRoot 'Installer\BuildSetup.ps1') -MakeNSIS $MakeNSIS
    }
    Write-Output 'Pawstep is ready.'
} finally {
    Pop-Location
    foreach ($file in @($assets,$curTest,$motionTest,$exporter,$artwork)) {
        if ($file -and (Test-Path -LiteralPath $file -PathType Leaf)) { Remove-Item -LiteralPath $file }
    }
    if ((Test-Path -LiteralPath $tempBuild) -and -not (Get-ChildItem -LiteralPath $tempBuild -Force)) {
        Remove-Item -LiteralPath $tempBuild
    }
}

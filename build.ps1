param([switch]$CheckOnly)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$destination = Join-Path $PSScriptRoot '发布\小豆泥.exe'
New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
$verification = Join-Path $PSScriptRoot 'verification'
$build = Join-Path $PSScriptRoot 'AzukiDesk.build.exe'
$refs = foreach ($ref in 'WindowsBase','PresentationCore','PresentationFramework','System.Xaml','System.Windows.Forms','System.Drawing','System.Xml','System.Core') {
    $lib = Join-Path $framework ($ref + '.dll')
    if (!(Test-Path -LiteralPath $lib)) { $lib = Join-Path $framework ('WPF\' + $ref + '.dll') }
    "/reference:$lib"
}
$common = @('/nologo','/target:winexe','/optimize+','/codepage:65001','/resource:greeting.wav,handover.wav','/resource:clack\black.png,clack-black.png','/resource:drinks\heytea.png,heytea.png','/resource:drinks\alittle.png,alittle.png') + $refs
$files = @('Drinks.cs','DrinkCheck.cs','Fullscreen.cs','App.cs','Scene.cs','Motion.cs','Rig.cs','Curiosity.cs','ToyBox.cs','StickerPoses.cs','Story.cs','DeskLife.cs','Engine.cs','Verification.cs','UiCheck.cs')
& (Join-Path $framework 'csc.exe') @common "/out:$build" @files
if ($LASTEXITCODE) { throw 'Build failed' }
$result = Start-Process -FilePath $build -ArgumentList @('--verify', ('"' + $verification + '"')) -WindowStyle Hidden -PassThru -Wait
if ($result.ExitCode) { throw (Get-Content -Raw -LiteralPath (Join-Path $verification 'result.txt')) }
$ico = Join-Path $verification 'cat.ico'
& (Join-Path $framework 'csc.exe') @common "/out:$build" "/win32icon:$ico" "/resource:$ico,cat.ico" @files
if ($LASTEXITCODE) { throw 'Final build failed' }
$result = Start-Process -FilePath $build -ArgumentList @('--verify', ('"' + $verification + '"')) -WindowStyle Hidden -PassThru -Wait
if ($result.ExitCode) { throw (Get-Content -Raw -LiteralPath (Join-Path $verification 'result.txt')) }
if (!$CheckOnly) { Copy-Item -LiteralPath $build -Destination $destination -Force }
Write-Output (Get-Content -Raw -LiteralPath (Join-Path $verification 'result.txt'))
} finally { Pop-Location }

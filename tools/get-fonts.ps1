# Downloads the open-source (SIL Open Font License) fonts bundled with the widget
# into src/GameBarClock/Assets/Fonts. Run before building; CI does this automatically.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$dest = Join-Path $PSScriptRoot '..\src\GameBarClock\Assets\Fonts'
New-Item -ItemType Directory -Force -Path $dest | Out-Null

$base = 'https://raw.githubusercontent.com/google/fonts/main/ofl'
$files = @(
    @{ Url = "$base/orbitron/Orbitron%5Bwght%5D.ttf";         Name = 'Orbitron.ttf' },
    @{ Url = "$base/orbitron/OFL.txt";                        Name = 'Orbitron-OFL.txt' },
    @{ Url = "$base/rajdhani/Rajdhani-Light.ttf";             Name = 'Rajdhani-Light.ttf' },
    @{ Url = "$base/rajdhani/Rajdhani-Regular.ttf";           Name = 'Rajdhani-Regular.ttf' },
    @{ Url = "$base/rajdhani/Rajdhani-SemiBold.ttf";          Name = 'Rajdhani-SemiBold.ttf' },
    @{ Url = "$base/rajdhani/Rajdhani-Bold.ttf";              Name = 'Rajdhani-Bold.ttf' },
    @{ Url = "$base/rajdhani/OFL.txt";                        Name = 'Rajdhani-OFL.txt' },
    @{ Url = "$base/jetbrainsmono/JetBrainsMono%5Bwght%5D.ttf"; Name = 'JetBrainsMono.ttf' },
    @{ Url = "$base/jetbrainsmono/OFL.txt";                   Name = 'JetBrainsMono-OFL.txt' },
    @{ Url = "$base/sharetechmono/ShareTechMono-Regular.ttf"; Name = 'ShareTechMono-Regular.ttf' },
    @{ Url = "$base/sharetechmono/OFL.txt";                   Name = 'ShareTechMono-OFL.txt' }
)

foreach ($f in $files) {
    $out = Join-Path $dest $f.Name
    Write-Host "Downloading $($f.Name)"
    Invoke-WebRequest -Uri $f.Url -OutFile $out -UseBasicParsing
    Write-Host ("  {0:N0} bytes" -f (Get-Item $out).Length)
}
Write-Host "Fonts ready in $dest"

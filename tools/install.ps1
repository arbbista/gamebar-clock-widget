<#
  Installs or updates the Game Bar Clock widget from the folder this script sits in.

  1. Trusts the widget's self-signed certificate in Local Machine > Trusted People
     (only the first time; asks for admin rights once).
  2. Installs the app for the current user.

  Run:  powershell -ExecutionPolicy Bypass -File .\install.ps1
#>
param([switch]$SkipCertificate)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot

$package = Get-ChildItem $here -Recurse -Include *.msix, *.appx |
    Where-Object { $_.FullName -notmatch '\\Dependencies\\' } |
    Select-Object -First 1
$certFile = Get-ChildItem $here -Recurse -Filter *.cer | Select-Object -First 1
if (-not $package) { throw "No .msix package found under $here" }
Write-Host "Package: $($package.Name)"

if (-not $SkipCertificate) {
    if (-not $certFile) { throw "No .cer file found under $here" }
    $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 $certFile.FullName
    $trusted = Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object { $_.Thumbprint -eq $cert.Thumbprint }
    if ($trusted) {
        Write-Host "Certificate already trusted ($($cert.Subject))"
    } else {
        Write-Host "Trusting certificate $($cert.Subject) in Local Machine > Trusted People (admin prompt)..."
        $cmd = "Import-Certificate -FilePath '$($certFile.FullName)' -CertStoreLocation Cert:\LocalMachine\TrustedPeople"
        $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($cmd))
        Start-Process powershell -Verb RunAs -Wait -ArgumentList "-NoProfile -EncodedCommand $encoded"
        $trusted = Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object { $_.Thumbprint -eq $cert.Thumbprint }
        if (-not $trusted) { throw "Certificate was not trusted; the install would fail. Approve the admin prompt and run again." }
        Write-Host "Certificate trusted."
    }
}

# -ForceApplicationShutdown closes running widgets so an update can replace them; Game Bar
# reopens pinned widgets the next time it shows them. The stopwatch time is saved, not lost.
try {
    Add-AppxPackage -Path $package.FullName -ForceUpdateFromAnyVersion -ForceApplicationShutdown
} catch {
    # Usually means a framework package (.NET Native / VCLibs) is missing; install the bundled ones too.
    Write-Host "Retrying with bundled dependencies: $($_.Exception.Message)"
    $deps = @(Get-ChildItem $here -Recurse -Include *.appx, *.msix |
        Where-Object { $_.FullName -match '\\Dependencies\\x64\\' } |
        ForEach-Object { $_.FullName })
    Add-AppxPackage -Path $package.FullName -DependencyPath $deps -ForceUpdateFromAnyVersion -ForceApplicationShutdown
}

Write-Host ""
Write-Host "Installed. Press Win+G, open the Widgets menu, choose 'Clock and stopwatch' and pin it. For the center dot, open the clock's settings (gear), press 'Center dot' at the top and pin the dot."

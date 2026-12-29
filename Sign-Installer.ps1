<#
.SYNOPSIS
    Signs SpaceImpact1108-Setup.exe with a trusted Authenticode Code Signing Certificate.

.NOTES
    Windows SmartScreen ("Windows protected your PC") ONLY disappears automatically
    across other people's Windows PCs when an executable is signed with a REAL
    Code Signing Certificate issued by a publicly trusted Certificate Authority (CA),
    such as DigiCert, Sectigo, SSL.com, GlobalSign, or Microsoft Azure Trusted Signing.

    Self-signed certificates or unsigned manifests will NOT suppress SmartScreen on
    another desktop.
#>
param(
    [string]$PfxPath,
    [string]$TimestampServer = "http://timestamp.digicert.com"
)

$ErrorActionPreference = "Stop"
$setupExe = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "SpaceImpact1108-Setup.exe"

if (-not (Test-Path $setupExe)) {
    throw "SpaceImpact1108-Setup.exe not found at $setupExe"
}

if (-not $PfxPath) {
    Write-Host "Usage: .\Sign-Installer.ps1 -PfxPath C:\path\to\your-cert.pfx" -ForegroundColor Yellow
    Write-Host "Current signature status:" -ForegroundColor Cyan
    Get-AuthenticodeSignature $setupExe | Format-List Status, StatusMessage, SignerCertificate
    exit 0
}

$cert = Get-PfxCertificate -FilePath $PfxPath
$res = Set-AuthenticodeSignature -FilePath $setupExe -Certificate $cert -TimestampServer $TimestampServer -HashAlgorithm SHA256
$res | Format-List Status, StatusMessage, Path

$hash = (Get-FileHash $setupExe -Algorithm SHA256).Hash
"$hash  SpaceImpact1108-Setup.exe" | Set-Content -Path (Join-Path (Split-Path -Parent $setupExe) "checksums.sha256") -Encoding ASCII
Write-Host "Updated checksums.sha256" -ForegroundColor Green

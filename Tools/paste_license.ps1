# Puts the Vuforia license key from YOUR clipboard into the Unity project. The key is never printed.
param(
  [string]$Config = 'D:\JohnCenaAR_Final\AR_JohnCena\Assets\Resources\VuforiaConfiguration.asset',
  [string]$TestValue
)
$key = if ($TestValue) { $TestValue } else { Get-Clipboard -Raw }
$key = ("$key" -replace '\s', '')
if ($key.Length -lt 300 -or $key -notmatch '^[A-Za-z0-9+/=]+$') {
  Write-Host 'The clipboard does not contain a license key. Copy the key again, then run this again.' -ForegroundColor Yellow
  exit 1
}
$text = [IO.File]::ReadAllText($Config)
$pattern = '(?m)^(\s*vuforiaLicenseKey:)[^\r\n]*'
if ([regex]::Matches($text, $pattern).Count -ne 1) { Write-Host 'License field not found.' -ForegroundColor Red; exit 1 }
$text = [regex]::Replace($text, $pattern, { param($m) $m.Groups[1].Value + ' ' + $key })
[IO.File]::WriteAllText($Config, $text, (New-Object Text.UTF8Encoding($false)))
Write-Host "Done. License key saved ($($key.Length) characters)." -ForegroundColor Green

# Ajoute BaddiePlayer à « Ouvrir avec » pour les fichiers .mp3.
# À lancer une fois, depuis le dossier publish (là où se trouve BaddiePlayer.exe) :
#   powershell -ExecutionPolicy Bypass -File .\register-mp3.ps1
param([string]$ExePath = (Join-Path $PSScriptRoot "BaddiePlayer.exe"))

$ExePath = (Resolve-Path $ExePath).Path
$base = "HKCU:\Software\Classes\Applications\BaddiePlayer.exe"

New-Item -Path "$base\shell\open\command" -Force | Out-Null
Set-ItemProperty -Path "$base\shell\open\command" -Name "(default)" -Value "`"$ExePath`" `"%1`""

New-Item -Path "$base\SupportedTypes" -Force | Out-Null
New-ItemProperty -Path "$base\SupportedTypes" -Name ".mp3" -Value "" -PropertyType String -Force | Out-Null

Write-Host "BaddiePlayer est proposé dans « Ouvrir avec » pour les .mp3."
Write-Host "Clic droit sur un .mp3 > Ouvrir avec > Choisir une autre application > BaddiePlayer."

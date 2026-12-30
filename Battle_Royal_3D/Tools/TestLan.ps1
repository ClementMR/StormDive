param([ValidateRange(1024,65535)][int]$Port=41781)

$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$binary=(Resolve-Path -LiteralPath (Join-Path $root 'Builds/Windows/STORMDIVE/STORMDIVE.exe')).Path
$checks=Join-Path $root 'Checks'
[void][System.IO.Directory]::CreateDirectory($checks)

function Start-StormdiveProbe([string]$Role,[string]$Options) {
    $log=Join-Path $checks ("LAN-"+$Role+".log")
    $arguments='-batchmode -nographics -sd-test '+$Role+' '+$Port+' '+$Options+' -logFile "'+$log+'"'
    Start-Process -FilePath $binary -ArgumentList $arguments -PassThru -WindowStyle Hidden
}

$server=Start-StormdiveProbe 'host' ''
Start-Sleep -Seconds 3
$guest=Start-StormdiveProbe 'client' '-sd-fresh'
foreach ($process in @($server,$guest)) {
    if (-not $process.WaitForExit(150000)) { throw "Processus bloqué $($process.Id)" }
}
foreach ($role in @('host','client')) {
    $lines=Get-Content -LiteralPath (Join-Path $checks ("LAN-"+$role+".log")) -Encoding UTF8
    $lines | Select-String 'PROFIL |LAN TEST|Exception:|LAN ·' | ForEach-Object {$_.Line}
    if (-not ($lines -match 'LAN TEST OK') -or ($lines -match 'Exception:|LAN TEST FAILED')) {
        throw "Échec de la vérification $role"
    }
}
if ($server.ExitCode -or $guest.ExitCode) { throw 'Code de sortie non nul' }

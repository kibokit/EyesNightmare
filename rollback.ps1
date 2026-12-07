param([string]$GamePath=(Join-Path ([Environment]::GetFolderPath('Desktop')) 'eyes-2.2-windows'),[string]$BackupName='')
$ErrorActionPreference='Stop'
$GamePath=(Resolve-Path -LiteralPath $GamePath).Path
if(Get-Process -Name 'eyes-2.2-windows' -ErrorAction SilentlyContinue){throw 'Close Eyes before restoring.'}
$base=Join-Path $GamePath 'ModBackups';$pointer=Join-Path $base 'Nightmare-latest.txt'
if(!$BackupName){$BackupName=(Get-Content -LiteralPath $pointer -Raw).Trim()}
if($BackupName -notmatch '^Nightmare-[A-Za-z0-9-]+$'){throw 'Invalid backup name.'}
$backup=Join-Path $base $BackupName;$records=@(Get-Content -LiteralPath (Join-Path $backup 'manifest.json') -Raw|ConvertFrom-Json)
$allowed=@('eyes-2.2-windows_Data\Managed\EyesNightmareRuntime.dll','eyes-2.2-windows_Data\Managed\Assembly-UnityScript.dll','Mods\Nightmare.dll','Mods\Nightmare.modinfo')
foreach($r in $records){if($allowed -notcontains $r.Relative){throw 'Invalid backup manifest.'};$dest=Join-Path $GamePath $r.Relative;if(!(Test-Path -LiteralPath $dest) -or (Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ne $r.InstalledHash){throw "Files changed since install: $dest. Not overwriting; inspect backup manually."};if($r.Existed -and !(Test-Path -LiteralPath (Join-Path $backup $r.Relative))){throw 'Incomplete backup.'}}
foreach($r in $records){$dest=Join-Path $GamePath $r.Relative;if($r.Existed){Copy-Item -LiteralPath (Join-Path $backup $r.Relative) -Destination $dest -Force}else{Remove-Item -LiteralPath $dest -Force}}
Write-Host 'Previous files restored. Run history, favorites and settings retained.'

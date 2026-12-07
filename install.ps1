param([string]$GamePath=(Join-Path ([Environment]::GetFolderPath('Desktop')) 'eyes-2.2-windows'),[string]$CecilPath='', [switch]$BuildOnly, [switch]$CompileFromSource, [string]$BuildPath="")
$ErrorActionPreference='Stop'
$GamePath=(Resolve-Path -LiteralPath $GamePath).Path
$managed=Join-Path $GamePath 'eyes-2.2-windows_Data\Managed'
function Assert-Closed { if(Get-Process -Name 'eyes-2.2-windows' -ErrorAction SilentlyContinue){throw 'Close Eyes before installation.'} }
Assert-Closed
$unity=Join-Path $managed 'UnityEngine.dll'
if(!(Test-Path -LiteralPath (Join-Path $GamePath 'eyes-2.2-windows.exe')) -or !(Test-Path -LiteralPath $unity)){throw 'Invalid Eyes game path.'}
if((Get-FileHash -LiteralPath $unity -Algorithm SHA256).Hash.ToLowerInvariant() -ne '36eaf3144bc51d7bb6e1f7913cb26c0d039fe250df56da4f56d68166c8e81f40'){throw 'Unsupported Unity version; use Eyes 2.2 Windows.'}
foreach($f in @('EyesModRuntime.dll','EyesModAPI.dll')){if(!(Test-Path -LiteralPath (Join-Path $managed $f))){throw 'Install Eyes Mod Suite first.'}}
if([Reflection.AssemblyName]::GetAssemblyName((Join-Path $managed 'EyesModRuntime.dll')).Version.ToString() -ne '0.3.0.0'){throw 'Requires Eyes Mod Loader 0.3.0.'}
$out=if($BuildPath){$BuildPath}else{Join-Path $PSScriptRoot ('build-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Path $out|Out-Null
$useBin=(Test-Path -LiteralPath (Join-Path $PSScriptRoot 'bin')) -and !$CompileFromSource
$comp=@('Microsoft.NET\Framework\v3.5\csc.exe','Microsoft.NET\Framework\v4.0.30319\csc.exe','Microsoft.NET\Framework64\v4.0.30319\csc.exe')|ForEach-Object{Join-Path $env:WINDIR $_}|Where-Object{Test-Path -LiteralPath $_}|Select-Object -First 1
$desktop=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
if(!$useBin -and (!$comp -or !(Test-Path -LiteralPath $desktop))){throw 'Windows .NET Framework C# compiler not found.'}
$flags=@('/nologo','/noconfig','/nostdlib+','/target:library','/platform:x86','/langversion:Default','/optimize+')
$refs=@();foreach($f in @('mscorlib.dll','System.dll','UnityEngine.dll','Assembly-UnityScript.dll','Assembly-UnityScript-firstpass.dll','Assembly-CSharp-firstpass.dll','Assembly-CSharp.dll','Boo.Lang.dll','UnityScript.Lang.dll')){$p=Join-Path $managed $f;if(!(Test-Path -LiteralPath $p)){throw "Missing: $p"};$refs+="/reference:$p"}
$bridge=Join-Path $out 'EyesNightmareRuntime.dll';$mod=Join-Path $out 'Nightmare.dll';$original=Join-Path $managed 'Assembly-UnityScript.dll';$patched=Join-Path $out 'Assembly-UnityScript.dll'
Write-Host "Game: $GamePath`nEyes Nightmare 0.2.0 by Kibokit"
if($useBin){
 & (Join-Path $PSScriptRoot 'verify-binaries.ps1') -Source (Join-Path $PSScriptRoot 'bin') -Destination $out -Names @('EyesNightmareRuntime.dll','Nightmare.dll','Patcher.exe')
}else{
 Write-Host "Compiler: $comp"
& $comp @flags @refs "/out:$bridge" (Join-Path $PSScriptRoot 'Nightmare.cs') (Join-Path $PSScriptRoot 'SplitEye.cs')
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $bridge)){throw 'Runtime build failed; game untouched.'}
& $comp @flags @refs "/reference:$bridge" "/out:$mod" (Join-Path $PSScriptRoot 'Bootstrap.cs')
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $mod)){throw 'Mod build failed; game untouched.'}
}
$cecil=Join-Path $out 'Mono.Cecil.dll'
if($CecilPath){Copy-Item -LiteralPath (Resolve-Path -LiteralPath $CecilPath).Path -Destination $cecil}else{
 $existing=Join-Path $PSScriptRoot 'tools\Mono.Cecil.dll'
 if(Test-Path -LiteralPath $existing){Copy-Item -LiteralPath $existing -Destination $cecil}else{Write-Host 'Downloading pinned Mono.Cecil 0.11.5 (installer only)...';[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12;$pkg=Join-Path $out 'cecil.zip';$unpack=Join-Path $out 'cecil';Invoke-WebRequest -UseBasicParsing -Uri 'https://api.nuget.org/v3-flatcontainer/mono.cecil/0.11.5/mono.cecil.0.11.5.nupkg' -OutFile $pkg;Expand-Archive -LiteralPath $pkg -DestinationPath $unpack;Copy-Item -LiteralPath (Join-Path $unpack 'lib\net40\Mono.Cecil.dll') -Destination $cecil}
}
$patcher=Join-Path $out 'Patcher.exe'
if(!$useBin){
& $desktop /nologo /target:exe /platform:anycpu "/reference:$cecil" "/out:$patcher" (Join-Path $PSScriptRoot 'Patcher.cs')
if($LASTEXITCODE -ne 0){throw 'Patcher compilation failed; game untouched.'}
}
& $patcher $bridge $original $patched
if($LASTEXITCODE -ne 0 -or !(Test-Path -LiteralPath $patched)){throw 'Patching failed; game untouched.'}
if($BuildOnly){Write-Host "Build and patch succeeded. Game untouched. Output: $out" -ForegroundColor Green;return}
Assert-Closed
$items=@(
 @{Relative='eyes-2.2-windows_Data\Managed\EyesNightmareRuntime.dll';Source=$bridge},
 @{Relative='Mods\Nightmare.dll';Source=$mod},
 @{Relative='Mods\Nightmare.modinfo';Source=(Join-Path $PSScriptRoot 'Nightmare.modinfo')},
 @{Relative='eyes-2.2-windows_Data\Managed\Assembly-UnityScript.dll';Source=$patched}
)
$base=Join-Path $GamePath 'ModBackups';New-Item -ItemType Directory -Force -Path $base|Out-Null
$backup=Join-Path $base ('Nightmare-'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff')+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8));New-Item -ItemType Directory -Path $backup|Out-Null
$records=@();foreach($item in $items){$dest=Join-Path $GamePath $item.Relative;$saved=Join-Path $backup $item.Relative;$exists=Test-Path -LiteralPath $dest -PathType Leaf;if($exists){New-Item -ItemType Directory -Force -Path (Split-Path -Parent $saved)|Out-Null;Copy-Item -LiteralPath $dest -Destination $saved};$records+=[pscustomobject]@{Relative=$item.Relative;Existed=$exists;InstalledHash=(Get-FileHash -LiteralPath $item.Source -Algorithm SHA256).Hash}}
ConvertTo-Json -InputObject @($records) -Depth 3|Set-Content -LiteralPath (Join-Path $backup 'manifest.json') -Encoding UTF8
try{foreach($item in $items){$dest=Join-Path $GamePath $item.Relative;New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dest)|Out-Null;Copy-Item -LiteralPath $item.Source -Destination $dest -Force};Set-Content -LiteralPath (Join-Path $base 'Nightmare-latest.txt') -Value (Split-Path -Leaf $backup) -Encoding UTF8}
catch{$failure=$_;foreach($r in $records){try{$dest=Join-Path $GamePath $r.Relative;if($r.Existed){Copy-Item -LiteralPath (Join-Path $backup $r.Relative) -Destination $dest -Force}elseif(Test-Path -LiteralPath $dest){Remove-Item -LiteralPath $dest -Force}}catch{Write-Warning "Manual restore required: $($r.Relative): $_"}};throw $failure}
Write-Host "Installed Nightmare by Kibokit. Backup: $backup" -ForegroundColor Green

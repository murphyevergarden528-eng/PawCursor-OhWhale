param(
  [Parameter(Mandatory=$true)][string]$UpstreamPath,
  [switch]$Test
)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $up=(Resolve-Path -LiteralPath $UpstreamPath).Path
 $icon=Join-Path $up 'src\cat.ico'
 $dir=Join-Path $up 'sounds'
 if (!(Test-Path -LiteralPath $icon -PathType Leaf) -or !(Test-Path -LiteralPath $dir -PathType Container)) {
     throw 'Supply the local official PawCursor v1.5.4 source directory (the one containing src and sounds).'
 }
 $effects=@('meow','chirp','pat','tap','both','rub','drop','roll','fall','purr','sleep')
 $resources=foreach($s in $effects){
     $w=Join-Path $dir "$s.wav"
     if(!(Test-Path -LiteralPath $w -PathType Leaf)){throw "Missing upstream sound: $s"}
     "/resource:$w,$s.wav"
 }
 $cc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
 if(!(Test-Path -LiteralPath $cc -PathType Leaf)){throw '64-bit .NET Framework compiler required.'}
 $out=Join-Path $PSScriptRoot 'bin';New-Item -ItemType Directory -Path $out -Force | Out-Null
 $target=Join-Path $out 'PawCursor.exe'
 $files=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
 $uia=@('WindowsBase','UIAutomationTypes','UIAutomationClient') | ForEach-Object {
    $gac=Join-Path $env:WINDIR "Microsoft.NET\assembly\GAC_MSIL\$_"
    $ref=Get-ChildItem -LiteralPath $gac -Recurse -Filter "$_.dll" -File -ErrorAction SilentlyContinue | Select-Object -First 1
    if(!$ref){throw "Missing .NET Framework library: $_"}
    "/reference:$($ref.FullName)"
 }
 & $cc @uia /nologo /unsafe /codepage:65001 /optimize+ /platform:x64 /target:winexe "/win32icon:$icon" "/out:$target" @resources @files
 if($LASTEXITCODE){throw 'Build failed.'}
 if($Test){
   $t=Start-Process -FilePath $target -ArgumentList '--test' -WorkingDirectory $out -WindowStyle Hidden -PassThru
   if(!$t.WaitForExit(60000) -or $t.ExitCode -ne 0){throw 'Simulation regression failed.'}
   Write-Host 'Core PawCursor, desktop motion engine, Studio, and text cursor fade regressions passed.'
 }
 Get-FileHash -LiteralPath $target
} finally { Pop-Location }

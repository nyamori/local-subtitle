$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw '64-bit .NET Framework C# compiler is unavailable.' }
$dist = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$out = Join-Path $dist 'LocalSubtitle-Setup.exe'
$src = Join-Path $PSScriptRoot 'src\LocalSubtitle.cs'
$refs = @('/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.IO.Compression.dll','/reference:System.IO.Compression.FileSystem.dll','/reference:System.Web.Extensions.dll','/reference:System.Management.dll')
& $csc /nologo /target:winexe /platform:x64 /optimize+ @refs "/out:$out" $src
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
Get-Item -LiteralPath $out | Select-Object Name,Length,@{n='ProductVersion';e={$_.VersionInfo.ProductVersion}}
Get-FileHash -LiteralPath $out -Algorithm SHA256

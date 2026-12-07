param([string]$InnoCompiler, [switch]$AppOnly)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.Xml.Linq.dll','System.Xaml.dll','System.Web.Extensions.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Net.Http.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/r:' + (Join-Path $framework $_) }
New-Item -ItemType Directory -Path release -Force | Out-Null
$source = Get-ChildItem src -Filter '*.cs' | ForEach-Object FullName
New-Item -ItemType Directory -Path build -Force | Out-Null
& (Join-Path $framework 'csc.exe') /nologo /target:winexe /win32icon:Content/Artwork/learning-mark.ico /optimize+ /platform:x64 /out:build/HumanIntelligence.exe @refs @source
if ($LASTEXITCODE) { throw 'The desktop application did not compile.' }
Copy-Item -LiteralPath 'vendor/pdfium/pdfium.dll' -Destination build -Force
Copy-Item -LiteralPath Content -Destination build -Recurse -Force
Copy-Item -LiteralPath 'LICENSE' -Destination build -Force
Copy-Item -LiteralPath 'THIRD-PARTY-NOTICES.md' -Destination build -Force
Copy-Item -LiteralPath 'vendor/pdfium/BUILD_LICENSES' -Destination build -Recurse -Force
if ($AppOnly) { return }
$compiler = @($InnoCompiler,(Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),(Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
if (!$compiler) { throw 'Install Inno Setup 6 to build the installer.' }
& $compiler /Qp setup.iss
if ($LASTEXITCODE) { throw 'The installer did not compile.' }

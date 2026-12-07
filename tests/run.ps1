param([Parameter(Mandatory)][string]$InstalledFolder, [Parameter(Mandatory)][string]$TestFolder, [switch]$InteractiveOnly, [switch]$DeskOnly, [string]$LiveBilingualModel)
$ErrorActionPreference = 'Stop'
$appFile = Join-Path $InstalledFolder 'HumanIntelligence.exe'
$caseDir = Join-Path $TestFolder ('reader-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $caseDir | Out-Null
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.Xml.Linq.dll','System.Xaml.dll','System.Web.Extensions.dll','System.Net.Http.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/r:' + (Join-Path $framework $_) }
Copy-Item -LiteralPath $appFile -Destination $caseDir
Copy-Item -LiteralPath (Join-Path $InstalledFolder 'pdfium.dll') -Destination $caseDir
$checker = Join-Path $caseDir 'ReaderChecks.exe'
& (Join-Path $framework 'csc.exe') /nologo /platform:x64 /target:exe "/out:$checker" "/r:$appFile" @refs (Join-Path $PSScriptRoot 'ReaderChecks.cs')
if ($LASTEXITCODE) { throw 'Checks did not compile.' }
& $checker $InstalledFolder $caseDir
if ($LASTEXITCODE) { throw 'Reader checks failed.' }
$mvp = Join-Path $caseDir 'MvpChecks.exe'
& (Join-Path $framework 'csc.exe') /nologo /platform:x64 /target:exe "/out:$mvp" "/r:$appFile" @refs (Join-Path $PSScriptRoot 'MvpChecks.cs') (Join-Path $PSScriptRoot 'DeskChecks.cs') (Join-Path $PSScriptRoot 'StartingChecks.cs') (Join-Path $PSScriptRoot 'InteractiveChecks.cs') (Join-Path $PSScriptRoot 'LiveBilingual.cs') (Join-Path $PSScriptRoot 'BilingualChecks.cs')
if ($LASTEXITCODE) { throw 'MVP tests did not compile.' }
$mode = @(if ($LiveBilingualModel) { 'generate-bilingual', $LiveBilingualModel } elseif ($DeskOnly) { 'desk' } elseif ($InteractiveOnly) { 'interactive' } else { 'all' })
& $mvp $InstalledFolder $caseDir (Join-Path $PSScriptRoot 'fixtures') @mode
if ($LASTEXITCODE) { throw 'MVP checks failed.' }
Write-Output $caseDir


param([Parameter(Mandatory)][string]$EvidenceFolder,[switch]$InsideSandbox)
$ErrorActionPreference='Stop'
$project=Split-Path $PSScriptRoot
if($InsideSandbox){
    Start-Transcript -Path (Join-Path $EvidenceFolder 'clean-windows.log') -Force
    try {
        $installer=Join-Path $project 'release\Human-Intelligence-Setup.exe'
        $process=Start-Process -FilePath $installer -ArgumentList '/CURRENTUSER /VERYSILENT /NORESTART /SUPPRESSMSGBOXES' -Wait -PassThru -WindowStyle Hidden
        if($process.ExitCode){throw "Installation returned $($process.ExitCode)"}
        $dest=Join-Path $env:LOCALAPPDATA 'Programs\Human Intelligence Engineering'
        & (Join-Path $PSScriptRoot 'run.ps1') -InstalledFolder $dest -TestFolder $EvidenceFolder
        Set-Content -LiteralPath (Join-Path $EvidenceFolder 'result.txt') -Value 'PASS'
    } catch {
        Set-Content -LiteralPath (Join-Path $EvidenceFolder 'result.txt') -Value ('FAIL '+$_.Exception.Message)
        throw
    } finally {Stop-Transcript}
    return
}
$runner=Get-Command WindowsSandbox.exe -ErrorAction SilentlyContinue
if(!$runner){throw 'Windows Sandbox is unavailable. No clean-machine test was run.'}
New-Item -ItemType Directory -Path $EvidenceFolder -Force | Out-Null
$evidence=(Resolve-Path -LiteralPath $EvidenceFolder).Path
$case=Join-Path $evidence ('clean-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $case | Out-Null
$escapedProject=[Security.SecurityElement]::Escape($project)
$escapedCase=[Security.SecurityElement]::Escape($case)
$config=@"
<Configuration><Networking>Disable</Networking><ClipboardRedirection>Disable</ClipboardRedirection>
<MappedFolders>
<MappedFolder><HostFolder>$escapedProject</HostFolder><SandboxFolder>C:\HIE</SandboxFolder><ReadOnly>true</ReadOnly></MappedFolder>
<MappedFolder><HostFolder>$escapedCase</HostFolder><SandboxFolder>C:\Evidence</SandboxFolder><ReadOnly>false</ReadOnly></MappedFolder>
</MappedFolders>
<LogonCommand><Command>powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File C:\HIE\tests\clean-windows.ps1 -InsideSandbox -EvidenceFolder C:\Evidence</Command></LogonCommand>
</Configuration>
"@
$file=Join-Path $case 'verification.wsb'
Set-Content -LiteralPath $file -Value $config -Encoding UTF8
Start-Process -FilePath $runner.Source -ArgumentList ('"'+$file+'"') -WindowStyle Hidden
$end=[DateTime]::UtcNow.AddMinutes(8)
$result=Join-Path $case 'result.txt'
while(!(Test-Path -LiteralPath $result) -and [DateTime]::UtcNow -lt $end){Start-Sleep -Seconds 2}
if(!(Test-Path -LiteralPath $result)){throw "No sandbox result. Inspect $case"}
$outcome=Get-Content -Raw -LiteralPath $result
if($outcome.Trim() -ne 'PASS'){throw $outcome}
Write-Output "Clean disconnected Windows checks passed. Evidence at $case"

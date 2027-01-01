param(
    [string]$Log='E:\SteamLibrary\steamapps\common\Nuclear Option\BepInEx\LogOutput.log',
    [string]$Backups='E:\NO-MODS\backups'
)
$ErrorActionPreference='Stop'
$paths=@()
if(Test-Path -LiteralPath $Log){$paths+=Get-Item -LiteralPath $Log}
if(Test-Path -LiteralPath $Backups){
    $paths+=Get-ChildItem -LiteralPath $Backups -Directory -Filter 'CNO-Extensions-*' |
        ForEach-Object {Get-ChildItem -LiteralPath $_.FullName -File -Filter LogOutput.log}
}
$seen=@{}
$sessions=@(foreach($file in ($paths | Sort-Object LastWriteTime -Descending)){
    $hash=(Get-FileHash -LiteralPath $file.FullName).Hash
    if($seen[$hash]){continue}
    $seen[$hash]=$true
    # Allow numeric fields and a bounded stage identifier, never raw logs.
    $records=@(foreach($line in [IO.File]::ReadLines($file.FullName)){
        if($line -match '^\[Info\s*:\s*CNO Extensions\]\s+(Development build [0-9.]+|Portal |Perf [A-Za-z0-9/-]+ (?:(?:[A-Za-z0-9_]+=-?[0-9.]+(?:km)?|peak_stage=[a-z_]{1,32})(?:\s+|$))+$)'){
            $Matches[1]
        }
    })
    if($records -match '^Perf '){
        @{date=$file.LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss');lines=$records}
    }
})
$json=ConvertTo-Json -InputObject $sessions -Compress -Depth 4
$template=Get-Content "$PSScriptRoot\assets\performance-template.html" -Raw -Encoding UTF8
$output=Join-Path $PSScriptRoot 'flight-report.html'
Set-Content -LiteralPath $output -Value $template.Replace('/*records*/[]',$json) -Encoding UTF8
Write-Output "$($sessions.Count) unique logs with frame summaries: $output"

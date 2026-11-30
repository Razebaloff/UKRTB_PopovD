param(
    [string]$Container = 'LP_Popov',
    [string]$Database = 'HockeyCentre',
    [string]$DbUser = 'PopovD',
    [string]$OutputDirectory = $PSScriptRoot
)
$ErrorActionPreference = 'Stop'
$stamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$remote = "/tmp/hockey_$([guid]::NewGuid().ToString('N')).dump"
$output = Join-Path $OutputDirectory "HockeyCentre_$stamp.dump"
if (Test-Path $output) { throw 'Backup file already exists.' }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
try {
    docker exec $Container pg_dump -U $DbUser -d $Database -Fc --no-owner --no-acl -f $remote
    if ($LASTEXITCODE -ne 0) { throw 'pg_dump failed.' }
    docker exec $Container pg_restore --list $remote | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'pg_restore --list failed.' }
    docker cp "${Container}:$remote" $output
    if ($LASTEXITCODE -ne 0) { throw 'docker cp failed.' }
    Get-FileHash -Algorithm SHA256 $output
} finally {
    docker exec $Container rm -f $remote | Out-Null
}

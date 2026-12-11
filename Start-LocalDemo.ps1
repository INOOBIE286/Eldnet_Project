[CmdletBinding()]
param(
    [string]$MySqlBin = 'C:\Program Files\MySQL\MySQL Server 8.0\bin',
    [ValidateRange(1024, 65535)][int]$WebPort = 5180
)

$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$serverExe = Join-Path $MySqlBin 'mysqld.exe'
$clientExe = Join-Path $MySqlBin 'mysql.exe'
$adminExe = Join-Path $MySqlBin 'mysqladmin.exe'
foreach ($exe in @($serverExe, $clientExe, $adminExe)) {
    if (!(Test-Path -LiteralPath $exe)) {
        throw 'Set -MySqlBin to the bin folder of your MySQL Server installation.'
    }
}

# Use a dedicated loopback instance so the installed MySQL service and its data are untouched.
$listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$listener.Start()
$dbPort = $listener.LocalEndpoint.Port
$listener.Stop()

$tempBase = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$working = Join-Path $tempBase ('leavedesk-demo-' + [Guid]::NewGuid().ToString('N'))
$data = Join-Path $working 'data'
$bootstrap = Join-Path $working 'bootstrap.sql'
$adminPassword = [Guid]::NewGuid().ToString('N')
$appPassword = [Guid]::NewGuid().ToString('N')
$oldPassword = $env:MYSQL_PWD
$oldConnection = $env:ConnectionStrings__LeaveDesk
$oldEnvironment = $env:ASPNETCORE_ENVIRONMENT
$server = $null

try {
    New-Item -ItemType Directory -Path $data -Force | Out-Null
    @"
ALTER USER 'root'@'localhost' IDENTIFIED BY '$adminPassword';
CREATE USER 'leavedesk'@'127.0.0.1' IDENTIFIED BY '$appPassword';
GRANT SELECT, INSERT, UPDATE, DELETE ON leave_desk.* TO 'leavedesk'@'127.0.0.1';
"@ | Set-Content -LiteralPath $bootstrap -Encoding ascii
    & $serverExe --no-defaults --initialize-insecure "--datadir=$data"
    if ($LASTEXITCODE) { throw 'Could not initialize the demo database.' }

    $server = Start-Process -FilePath $serverExe -ArgumentList @(
        '--no-defaults', ('--datadir="' + $data + '"'), ('--init-file="' + $bootstrap + '"'),
        '--bind-address=127.0.0.1', "--port=$dbPort", '--mysqlx=OFF'
    ) -WindowStyle Hidden -PassThru

    $env:MYSQL_PWD = $adminPassword
    $client = @('--no-defaults', '-h', '127.0.0.1', '-P', "$dbPort", '-u', 'root')
    foreach ($attempt in 1..30) {
        & $adminExe @client --connect-timeout=1 --silent ping 2>$null
        if ($LASTEXITCODE -eq 0 -or $server.HasExited) { break }
        Start-Sleep -Milliseconds 300
    }
    if ($LASTEXITCODE -or $server.HasExited) { throw 'The demo database did not start.' }

    foreach ($file in @('01-schema.sql', '02-demo-data.sql')) {
        Get-Content -Raw -LiteralPath (Join-Path $project "database/$file") | & $clientExe @client
        if ($LASTEXITCODE) { throw "Could not import $file." }
    }
    Remove-Item -LiteralPath $bootstrap
    $env:MYSQL_PWD = $oldPassword
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:ConnectionStrings__LeaveDesk = "Server=127.0.0.1;Port=$dbPort;Database=leave_desk;User ID=leavedesk;Password=$appPassword;SslMode=Preferred"
    Write-Host "Open http://localhost:$WebPort after the server starts. Press Ctrl+C to stop and reset the demo."
    dotnet run --project (Join-Path $project 'src/LeaveDesk') --no-launch-profile -- --urls "http://localhost:$WebPort"
    if ($LASTEXITCODE -and $LASTEXITCODE -ne -1073741510) { throw 'Leave Desk stopped with an error.' }
}
finally {
    if ($server -and !$server.HasExited) {
        $env:MYSQL_PWD = $adminPassword
        & $adminExe @client shutdown
        $server.WaitForExit(5000) | Out-Null
    }
    $env:MYSQL_PWD = $oldPassword
    $env:ConnectionStrings__LeaveDesk = $oldConnection
    $env:ASPNETCORE_ENVIRONMENT = $oldEnvironment
    if ((!$server -or $server.HasExited) -and (Test-Path -LiteralPath $working)) {
        $resolved = (Resolve-Path -LiteralPath $working).Path
        if ($resolved -eq $working -and
            [IO.Path]::GetDirectoryName($resolved) -eq $tempBase.TrimEnd('\') -and
            [IO.Path]::GetFileName($resolved) -match '^leavedesk-demo-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}

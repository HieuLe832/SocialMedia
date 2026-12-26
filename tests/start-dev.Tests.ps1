$ErrorActionPreference = 'Stop'

function Assert-Equal($Expected, $Actual) {
    if ($Expected -cne $Actual) {
        throw "Expected '$Expected', got '$Actual'."
    }
}

$root = Split-Path -Parent $PSScriptRoot
$fixture = Join-Path ([IO.Path]::GetTempPath()) "socialmedia dev $([guid]::NewGuid())"
$global:StartDevTestCommands = [Collections.Generic.List[object]]::new()
$global:StartDevTestDockerExitCode = 0

function Record-Command($Name, $Arguments) {
    $global:StartDevTestCommands.Add(@{
        Name = $Name
        Arguments = $Arguments -join '|'
        Directory = (Get-Location).Path
    })
    $global:LASTEXITCODE = 0
}

function wt.exe { Record-Command 'wt' $args }
function docker {
    Record-Command 'docker' $args
    $global:LASTEXITCODE = $global:StartDevTestDockerExitCode
}
function dotnet { Record-Command 'dotnet' $args }
function npm.cmd { Record-Command 'npm' $args }

try {
    New-Item -ItemType Directory -Path $fixture | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $fixture 'frontend') | Out-Null
    Copy-Item -LiteralPath (Join-Path $root 'start-dev.ps1') -Destination $fixture
    Copy-Item -LiteralPath (Join-Path $root '.env.example') -Destination $fixture
    $launcher = Join-Path $fixture 'start-dev.ps1'

    & $launcher
    Assert-Equal 1 $global:StartDevTestCommands.Count
    Assert-Equal 'wt' $global:StartDevTestCommands[0].Name
    $expectedTerminal = @(
        "-w|new|--maximized|new-tab|--title|Backend|--suppressApplicationTitle|--startingDirectory|$fixture"
        "powershell.exe|-NoLogo|-NoProfile|-ExecutionPolicy|Bypass|-NoExit|-File|$launcher|-Mode|Backend"
        ";|split-pane|-V|--title|Frontend|--suppressApplicationTitle|--startingDirectory|$fixture"
        "powershell.exe|-NoLogo|-NoProfile|-ExecutionPolicy|Bypass|-NoExit|-File|$launcher|-Mode|Frontend"
    ) -join '|'
    Assert-Equal $expectedTerminal $global:StartDevTestCommands[0].Arguments

    $global:StartDevTestCommands.Clear()
    & $launcher -Mode Backend
    $envFile = Join-Path $fixture '.env'
    $configuration = Get-Content -LiteralPath $envFile -Raw
    if ($configuration -notmatch '(?m)^Auth__SigningKey=[0-9a-f]{64}\r?$') {
        throw 'The launcher did not save a random signing key.'
    }
    Assert-Equal 'Host=localhost;Port=55432;Database=socialmedia;Username=socialmedia;Password=socialmedia_local_dev' $env:ConnectionStrings__DefaultConnection
    Assert-Equal 'Development' $env:ASPNETCORE_ENVIRONMENT
    Assert-Equal 'docker,dotnet,dotnet,dotnet,dotnet,dotnet' ($global:StartDevTestCommands.Name -join ',')
    Assert-Equal 'compose|up|-d|--wait' $global:StartDevTestCommands[0].Arguments
    Assert-Equal 'tool|restore' $global:StartDevTestCommands[1].Arguments
    Assert-Equal 'restore|backend/SocialMedia.Api/SocialMedia.Api.csproj' $global:StartDevTestCommands[2].Arguments
    Assert-Equal 'build|backend/SocialMedia.Api/SocialMedia.Api.csproj|--no-restore' $global:StartDevTestCommands[3].Arguments
    Assert-Equal 'ef|database|update|--no-build|--project|backend/SocialMedia.Infrastructure/SocialMedia.Infrastructure.csproj|--startup-project|backend/SocialMedia.Api/SocialMedia.Api.csproj' $global:StartDevTestCommands[4].Arguments
    Assert-Equal 'run|--no-build|--project|backend/SocialMedia.Api/SocialMedia.Api.csproj|--launch-profile|http' $global:StartDevTestCommands[5].Arguments
    Assert-Equal $fixture $global:StartDevTestCommands[0].Directory

    $global:StartDevTestCommands.Clear()
    $global:StartDevTestDockerExitCode = 1
    $failed = $false
    try { & $launcher -Mode Backend } catch { $failed = $true }
    Assert-Equal $true $failed
    Assert-Equal 1 $global:StartDevTestCommands.Count
    if ($configuration -cne (Get-Content -LiteralPath $envFile -Raw)) {
        throw 'The existing .env file changed when restarting the backend.'
    }

    $global:StartDevTestCommands.Clear()
    & $launcher -Mode Frontend
    Assert-Equal 'npm,npm' ($global:StartDevTestCommands.Name -join ',')
    Assert-Equal 'ci|--prefer-offline|--no-audit|--no-fund' $global:StartDevTestCommands[0].Arguments
    Assert-Equal 'run|dev|--|--strictPort' $global:StartDevTestCommands[1].Arguments
    Assert-Equal (Join-Path $fixture 'frontend') $global:StartDevTestCommands[0].Directory

    Write-Host 'PowerShell launcher tests passed.'
} finally {
    foreach ($entry in @('.env', '.env.example', 'start-dev.ps1', 'frontend')) {
        $path = Join-Path $fixture $entry
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
    }
    if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture }
}

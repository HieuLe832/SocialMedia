param(
    [ValidateSet('All', 'Backend', 'Frontend')]
    [string]$Mode = 'All'
)

$ErrorActionPreference = 'Stop'

function Invoke-CheckedCommand([string]$Command, [string[]]$CommandArgs) {
    & $Command @CommandArgs
    if ($LASTEXITCODE -ne 0) {
        throw "$Command failed (exit code $LASTEXITCODE)."
    }
}

function New-SigningKey {
    $bytes = New-Object byte[] 32
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($bytes)
        return [BitConverter]::ToString($bytes).Replace('-', '').ToLowerInvariant()
    } finally {
        $random.Dispose()
    }
}

if ($Mode -eq 'All') {
    $shellArgs = @('powershell.exe', '-NoLogo', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-NoExit', '-File', $PSCommandPath, '-Mode')
    $terminalArgs = @('-w', 'new', '--maximized', 'new-tab', '--title', 'Backend', '--suppressApplicationTitle', '--startingDirectory', $PSScriptRoot) +
        $shellArgs + @('Backend', ';', 'split-pane', '-V', '--title', 'Frontend', '--suppressApplicationTitle', '--startingDirectory', $PSScriptRoot) +
        $shellArgs + @('Frontend')
    & wt.exe @terminalArgs
    return
}

Push-Location -LiteralPath $PSScriptRoot
try {
    if ($Mode -eq 'Frontend') {
        Set-Location -LiteralPath 'frontend'
        Write-Host 'Installing frontend dependencies...'
        Invoke-CheckedCommand 'npm.cmd' @('ci', '--prefer-offline', '--no-audit', '--no-fund')
        Invoke-CheckedCommand 'npm.cmd' @('run', 'dev', '--', '--strictPort')
        return
    }

    $envFile = Join-Path $PSScriptRoot '.env'
    if (-not (Test-Path -LiteralPath $envFile)) {
        $key = New-SigningKey
        $template = Get-Content -LiteralPath '.env.example' -Raw -Encoding UTF8
        $configuration = $template -replace '(?m)^Auth__SigningKey=\r?$', "Auth__SigningKey=$key"
        [IO.File]::WriteAllText($envFile, $configuration)
    }

    foreach ($line in Get-Content -LiteralPath $envFile -Encoding UTF8) {
        if ($line -match '^\s*(#.*)?$') { continue }
        if ($line -notmatch '^\s*([A-Za-z_][A-Za-z0-9_]*)\s*=\s*(.*?)\s*$') {
            throw 'Invalid environment variable assignment in .env.'
        }

        $name = $Matches[1]
        $value = $Matches[2]
        if ($value -match '^(["''])(.*?)\1(?:\s+#.*)?$') {
            $value = $Matches[2]
        } else {
            $value = $value -replace '\s+#.*$', ''
        }
        [Environment]::SetEnvironmentVariable($name, $value, 'Process')
    }

    if (-not $env:Auth__SigningKey) { $env:Auth__SigningKey = New-SigningKey }
    $env:ASPNETCORE_ENVIRONMENT = 'Development'

    $project = 'backend/SocialMedia.Api/SocialMedia.Api.csproj'
    $migrations = 'backend/SocialMedia.Infrastructure/SocialMedia.Infrastructure.csproj'

    Write-Host 'Starting development services...'
    Invoke-CheckedCommand 'docker' @('compose', 'up', '-d', '--wait')
    Write-Host 'Restoring, building and migrating the backend...'
    Invoke-CheckedCommand 'dotnet' @('tool', 'restore')
    Invoke-CheckedCommand 'dotnet' @('restore', $project)
    Invoke-CheckedCommand 'dotnet' @('build', $project, '--no-restore')
    Invoke-CheckedCommand 'dotnet' @('ef', 'database', 'update', '--no-build', '--project', $migrations, '--startup-project', $project)
    Invoke-CheckedCommand 'dotnet' @('run', '--no-build', '--project', $project, '--launch-profile', 'http')
} finally {
    Pop-Location
}

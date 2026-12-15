# First-time setup of the Tazkarti API on Windows.
#
# What it does:
#   1. Checks that the .NET 11 SDK is installed
#   2. Restores the NuGet packages and the dotnet-ef tool
#   3. Saves the database connection string in user-secrets (not in the repo)
#   4. Creates the database and its tables
#   5. Starts the API if -Run is given
#
# Usage, from the repository root:
#   powershell -ExecutionPolicy Bypass -File .\scripts\setup.ps1
#   powershell -ExecutionPolicy Bypass -File .\scripts\setup.ps1 -Run
#
# The database settings can be changed with parameters, for example:
#   .\scripts\setup.ps1 -DbUser postgres -DbName TazkartiDb -DbPort 5432
#
# The PostgreSQL password is asked for and hidden while typing.
# To run without the prompt, set the TAZKARTI_DB_PASSWORD environment variable first.

param(
    [string]$DbHost = "localhost",
    [int]$DbPort = 5432,
    [string]$DbUser = "postgres",
    [string]$DbName = "TazkartiDb",
    [switch]$Run
)

$ErrorActionPreference = "Stop"
$projectDir = Join-Path $PSScriptRoot "..\Tazkarti.API"

function Stop-Setup([string]$message) {
    Write-Host ""
    Write-Host "Setup stopped: $message" -ForegroundColor Red
    Pop-Location
    exit 1
}

Push-Location $projectDir

# 1. .NET SDK
Write-Host "Checking the .NET SDK..."
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Stop-Setup "dotnet was not found. Install the .NET 11 SDK from https://dotnet.microsoft.com/download"
}
$sdks = dotnet --list-sdks
if (-not ($sdks | Where-Object { $_ -like "11.*" })) {
    Stop-Setup "the .NET 11 SDK is not installed. Install it from https://dotnet.microsoft.com/download"
}

# 2. Packages and tools
Write-Host "Restoring packages..."
dotnet restore
if ($LASTEXITCODE -ne 0) { Stop-Setup "dotnet restore failed." }

Write-Host "Restoring the dotnet-ef tool..."
dotnet tool restore
if ($LASTEXITCODE -ne 0) { Stop-Setup "dotnet tool restore failed." }

# 3. Connection string
$password = $env:TAZKARTI_DB_PASSWORD
if ([string]::IsNullOrEmpty($password)) {
    $securePassword = Read-Host "PostgreSQL password for user '$DbUser'" -AsSecureString
    $password = [System.Net.NetworkCredential]::new("", $securePassword).Password
}

$connectionString = "Host=$DbHost;Port=$DbPort;Database=$DbName;Username=$DbUser;Password=$password"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connectionString | Out-Null
if ($LASTEXITCODE -ne 0) { Stop-Setup "could not save the connection string in user-secrets." }
Write-Host "Saved the connection string in user-secrets (database '$DbName' on ${DbHost}:$DbPort)."

# 4. Database
Write-Host "Creating the database and applying migrations..."
dotnet ef database update
if ($LASTEXITCODE -ne 0) {
    Stop-Setup "could not reach the database. Check that PostgreSQL is running and that the password is correct, then run this script again."
}

Write-Host ""
Write-Host "Setup complete." -ForegroundColor Green
Write-Host "The demo events and accounts are added the first time the API starts:"
Write-Host "  Admin   admin@tazkarti.com / Admin@123"
Write-Host "  Client  client@tazkarti.com / Client@123"
Write-Host ""

# 5. Start the API
if ($Run) {
    Write-Host "Starting the API at http://localhost:5248 (Swagger at /swagger). Press Ctrl+C to stop."
    dotnet run --launch-profile http
}
else {
    Write-Host "Start the API with:"
    Write-Host "  cd Tazkarti.API"
    Write-Host "  dotnet run --launch-profile http"
}

Pop-Location

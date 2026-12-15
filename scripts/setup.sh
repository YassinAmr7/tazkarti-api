#!/usr/bin/env bash
# First-time setup of the Tazkarti API on macOS, Linux or Git Bash.
#
# What it does:
#   1. Checks that the .NET 11 SDK is installed
#   2. Restores the NuGet packages and the dotnet-ef tool
#   3. Saves the database connection string in user-secrets (not in the repo)
#   4. Creates the database and its tables
#   5. Starts the API if --run is given
#
# Usage, from the repository root:
#   ./scripts/setup.sh
#   ./scripts/setup.sh --run
#
# The database settings can be changed with environment variables, for example:
#   DB_USER=postgres DB_NAME=TazkartiDb DB_PORT=5432 ./scripts/setup.sh
#
# The PostgreSQL password is asked for and hidden while typing.
# To run without the prompt, set TAZKARTI_DB_PASSWORD first.

DB_HOST="${DB_HOST:-localhost}"
DB_PORT="${DB_PORT:-5432}"
DB_USER="${DB_USER:-postgres}"
DB_NAME="${DB_NAME:-TazkartiDb}"

stop_setup() {
  echo ""
  echo "Setup stopped: $1"
  exit 1
}

cd "$(dirname "$0")/../Tazkarti.API" || stop_setup "could not find the Tazkarti.API folder."

# 1. .NET SDK
echo "Checking the .NET SDK..."
if ! command -v dotnet > /dev/null; then
  stop_setup "dotnet was not found. Install the .NET 11 SDK from https://dotnet.microsoft.com/download"
fi
if ! dotnet --list-sdks | grep -q '^11\.'; then
  stop_setup "the .NET 11 SDK is not installed. Install it from https://dotnet.microsoft.com/download"
fi

# 2. Packages and tools
echo "Restoring packages..."
dotnet restore || stop_setup "dotnet restore failed."

echo "Restoring the dotnet-ef tool..."
dotnet tool restore || stop_setup "dotnet tool restore failed."

# 3. Connection string
PASSWORD="$TAZKARTI_DB_PASSWORD"
if [ -z "$PASSWORD" ]; then
  read -r -s -p "PostgreSQL password for user '$DB_USER': " PASSWORD
  echo ""
fi

CONNECTION_STRING="Host=$DB_HOST;Port=$DB_PORT;Database=$DB_NAME;Username=$DB_USER;Password=$PASSWORD"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "$CONNECTION_STRING" > /dev/null \
  || stop_setup "could not save the connection string in user-secrets."
echo "Saved the connection string in user-secrets (database '$DB_NAME' on $DB_HOST:$DB_PORT)."

# 4. Database
echo "Creating the database and applying migrations..."
dotnet ef database update \
  || stop_setup "could not reach the database. Check that PostgreSQL is running and that the password is correct, then run this script again."

echo ""
echo "Setup complete."
echo "The demo events and accounts are added the first time the API starts:"
echo "  Admin   admin@tazkarti.com / Admin@123"
echo "  Client  client@tazkarti.com / Client@123"
echo ""

# 5. Start the API
if [ "$1" = "--run" ]; then
  echo "Starting the API at http://localhost:5248 (Swagger at /swagger). Press Ctrl+C to stop."
  exec dotnet run --launch-profile http
fi

echo "Start the API with:"
echo "  cd Tazkarti.API"
echo "  dotnet run --launch-profile http"

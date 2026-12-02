$ErrorActionPreference = 'Stop'
docker compose --project-directory $PSScriptRoot stop postgres
exit $LASTEXITCODE

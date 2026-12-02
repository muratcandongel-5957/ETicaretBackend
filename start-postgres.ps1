$ErrorActionPreference = 'Stop'
docker compose --project-directory $PSScriptRoot up -d --wait postgres
exit $LASTEXITCODE

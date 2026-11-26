$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/ProjectManagement.Api/ProjectManagement.Api.csproj'
# Generate secrets locally. Never commit or share the output credentials.
function New-RandomBase64([int]$size) {
    $bytes = New-Object byte[] $size
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    return [Convert]::ToBase64String($bytes)
}
$existing = dotnet user-secrets list --project $project
if ($LASTEXITCODE -ne 0) { throw 'Unable to read user secrets.' }
if (-not ($existing -match '^Jwt:Key = .+')) {
    dotnet user-secrets set 'Jwt:Key' (New-RandomBase64 48) --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Unable to save JWT key.' }
}
if (-not ($existing -match '^SeedAdmin:Password = .+')) {
    $password = 'Dev!' + (New-RandomBase64 18)
    dotnet user-secrets set 'SeedAdmin:Password' $password --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Unable to save seed password.' }
    Write-Host "Local admin email: admin@example.com"
    Write-Host "Local admin password: $password"
} else {
    Write-Host 'Existing local seed password preserved. Use dotnet user-secrets list --project src/ProjectManagement.Api to view it privately.'
}
dotnet dev-certs https --trust
if ($LASTEXITCODE -ne 0) { throw 'Unable to trust the HTTPS certificate.' }
dotnet restore (Join-Path $PSScriptRoot 'ProjectManagement.sln')
if ($LASTEXITCODE -ne 0) { throw 'Package restore failed.' }
Write-Host 'Setup complete. Run the API with the https launch profile.'

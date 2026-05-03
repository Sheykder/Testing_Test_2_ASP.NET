

param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$VerbosePreference = 'Continue'

Write-Host "UserManagementSystem Build Script" -ForegroundColor Cyan
Write-Host "====================================" -ForegroundColor Cyan
Write-Host ""

$env:DOTNET_ROOT = "C:\Program Files\dotnet"
$env:DOTNET_ROOT_x64 = "C:\Program Files\dotnet"

Write-Host "Checking .NET SDK..." -ForegroundColor Yellow
& dotnet --version
& dotnet --info | Select-Object -First 10

Write-Host ""
Write-Host "Building solution..." -ForegroundColor Yellow

$projects = @(
    "UserManagementSystem.Domain",
    "UserManagementSystem.Data",
    "UserManagementSystem.Services",
    "UserManagementSystem.Tests",
    "UserManagementSystem.Services.Tests"
)

foreach ($project in $projects) {
    Write-Host "Building $project..." -ForegroundColor Cyan
    $projectPath = Join-Path $PSScriptRoot "$project\$project.csproj"

    if (-not (Test-Path $projectPath)) {
        Write-Host "  ⚠ Project file not found: $projectPath" -ForegroundColor Yellow
        continue
    }

    & dotnet build $projectPath -c $Configuration
    if ($LASTEXITCODE -ne 0) {
        Write-Host "  ✗ Failed to build $project" -ForegroundColor Red
        exit 1
    }
    Write-Host "  Successfully built $project" -ForegroundColor Green
}

Write-Host ""

if (-not $SkipTests) {
    Write-Host "Running tests..." -ForegroundColor Yellow

    Write-Host "Running unit tests..." -ForegroundColor Cyan
    $unitTestsPath = Join-Path $PSScriptRoot "UserManagementSystem.Services.Tests\UserManagementSystem.Services.Tests.csproj"
    & dotnet test $unitTestsPath -c $Configuration --verbosity normal

    if ($LASTEXITCODE -ne 0) {
        Write-Host "  ✗ Unit tests failed" -ForegroundColor Red
        exit 1
    }
    Write-Host "  ✓ Unit tests passed" -ForegroundColor Green

    Write-Host ""

    Write-Host "Running integration tests (requires LocalDB)..." -ForegroundColor Cyan
    $integrationTestsPath = Join-Path $PSScriptRoot "UserManagementSystem.Tests\UserManagementSystem.Tests.csproj"

    $sqlLocalDbExists = $null -ne (Get-Command sqllocaldb -ErrorAction SilentlyContinue)

    if ($sqlLocalDbExists) {
        & dotnet test $integrationTestsPath -c $Configuration --verbosity normal
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  ✗ Integration tests failed" -ForegroundColor Red
            exit 1
        }
        Write-Host "  ✓ Integration tests passed" -ForegroundColor Green
    }
    else {
        Write-Host "  SQL LocalDB not found
        Write-Host "    Install SQL LocalDB 
    }
}

Write-Host ""
Write-Host "Build completed successfully!"

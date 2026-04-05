<#
.SYNOPSIS
    Runs the full LLM code evaluation pipeline.

.DESCRIPTION
    Builds the solution and runs the orchestrator with specified options.

.PARAMETER Scenarios
    Comma-separated scenario IDs to run (default: all)

.PARAMETER LLMs
    Comma-separated LLM names to test (default: all enabled)

.PARAMETER Runs
    Number of runs per LLM/scenario for statistical validity (default: 1)

.PARAMETER NoCache
    Force fresh LLM API calls, ignoring cached responses

.EXAMPLE
    .\scripts\run-full-pipeline.ps1
    .\scripts\run-full-pipeline.ps1 -LLMs "gpt-4o,claude-sonnet" -Runs 3
    .\scripts\run-full-pipeline.ps1 -Scenarios "S01_UserRegistration" -LLMs "gpt-4o"
#>
param(
    [string]$Scenarios = "",
    [string]$LLMs = "",
    [int]$Runs = 1,
    [switch]$NoCache
)

$ErrorActionPreference = "Stop"
$solutionDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

Write-Host "=== LLM Code Evaluation Pipeline ===" -ForegroundColor Cyan
Write-Host "Solution: $solutionDir"

# Step 1: Build
Write-Host "`nBuilding solution..." -ForegroundColor Yellow
dotnet build "$solutionDir\Dissertation.sln" -c Release
if ($LASTEXITCODE -ne 0) { throw "Build failed" }

# Step 2: Run orchestrator
$args = @()
if ($Scenarios) { $args += "--scenarios"; $args += $Scenarios }
if ($LLMs) { $args += "--llms"; $args += $LLMs }
if ($Runs -gt 1) { $args += "--runs"; $args += $Runs.ToString() }
if ($NoCache) { $args += "--no-cache" }

Write-Host "`nRunning orchestrator..." -ForegroundColor Yellow
Write-Host "Args: $($args -join ' ')"

dotnet run --project "$solutionDir\src\LlmCodeEval.Orchestrator\LlmCodeEval.Orchestrator.csproj" -c Release -- @args

if ($LASTEXITCODE -ne 0) { throw "Orchestrator failed" }

Write-Host "`nPipeline complete!" -ForegroundColor Green

param(
  [ValidateSet("Debug", "Release")]
  [string]$Configuration = "Debug",
  [ValidateSet("Debug", "Release")]
  [string]$PublishConfiguration = "Release",
  [string]$RuntimeIdentifier = "win-x64",
  [switch]$SkipTests,
  [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$solutionPath = Join-Path $repoRoot "FlowSharp.sln"
$projectPath = Join-Path $repoRoot "FlowSharp.csproj"
$publishRoot = Join-Path $repoRoot "publish"
$publishOutput = Join-Path $publishRoot ("FlowSharp-{0}" -f $RuntimeIdentifier)
$singleFileWarningCodes = @("IL3000", "IL3001", "IL3002")
$singleFileWarningsAsErrors = $singleFileWarningCodes -join "%3B"

Set-Location $repoRoot

Write-Host "Restoring FlowSharp solution..."
dotnet restore $solutionPath

Write-Host "Building FlowSharp solution ($Configuration)..."
dotnet build $solutionPath -c $Configuration --no-restore

if (-not $SkipTests) {
  Write-Host "Testing FlowSharp solution ($Configuration)..."
  dotnet test $solutionPath -c $Configuration --no-restore
}

if (-not $SkipPublish) {
  Write-Host "Publishing FlowSharp single-file app ($PublishConfiguration, $RuntimeIdentifier)..."
  dotnet publish $projectPath `
    -c $PublishConfiguration `
    -r $RuntimeIdentifier `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    "-p:WarningsAsErrors=$singleFileWarningsAsErrors" `
    -o $publishOutput
}

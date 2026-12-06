<#
.SYNOPSIS
Publishes the C# analyzer into the extension's server\ folder.

.DESCRIPTION
Defaults assume this script sits in the extension's root folder and the C# project
folder sits next to the extension folder. Pass -Project if yours is elsewhere.

.EXAMPLE
.\publish-server.ps1

.EXAMPLE
.\publish-server.ps1 -Project C:\src\DomainTacticalPatternCompliance\DomainTacticalPatternCompliance.csproj
#>
param(
    [string]$Project,
    [string]$Output,
    [string]$Configuration = 'Release'
)

$Assembly = 'DomainTacticalPatternCompliance'   # must match SERVER_DLL in extension.ts

if (-not $Project) {
    $Project = Join-Path $PSScriptRoot 'LanguangeServer\DomainTacticalPatternCompliance\DomainTacticalPatternCompliance.csproj'
}
if (-not $Output) {
    $Output = Join-Path $PSScriptRoot 'vscode\server'
}

function Fail([string]$Message) {
    [Console]::Error.WriteLine("error: $Message")
    exit 1
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Fail "'dotnet' was not found on PATH. Install the .NET SDK."
}
if (-not (Test-Path $Project)) {
    Fail "project not found: $Project`nPass -Project <path to .csproj>, or edit the default in this script."
}

Write-Host "Publishing $Project ($Configuration) -> $Output"
& dotnet publish $Project -c $Configuration -o $Output --nologo
if ($LASTEXITCODE -ne 0) {
    Fail "dotnet publish failed (exit code $LASTEXITCODE)."
}

$Dll = Join-Path $Output "$Assembly.dll"
if (-not (Test-Path $Dll)) {
    Fail "$Dll was not produced. Check the project's AssemblyName."
}

# Smoke test: start the analyzer with an empty file list; it must answer with a JSON array.
# The analyzer writes its log line to stderr, which is discarded here.
$result = '{"files":[]}' | & dotnet $Dll 2>$null
if ($LASTEXITCODE -ne 0 -or -not (($result -join '').TrimStart().StartsWith('['))) {
    Fail "$Dll did not start correctly. Run it by hand to see why:`n  '{""files"":[]}' | dotnet ""$Dll"""
}

Write-Host "Done: $Dll" -ForegroundColor Green
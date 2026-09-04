# -*- mode: powershell -*-
# Wrapper to ensure correct working directory for cgr mcp-server
# Place this script somewhere and configure Cline to run:
#   powershell -ExecutionPolicy Bypass -Path "path\to\run_mcp_server.ps1"
# It will set the working directory to the project root (assuming this script is in <project>\tools\cgr)

# Function to write messages to stderr (so stdout remains clean for JSON-RPC)
function Write-Stderr([string]$Message = "") {
    if ($null -ne $Message) {
        [System.Console]::Error.WriteLine($Message)
    } else {
        [System.Console]::Error.WriteLine("")
    }
}

# Determine script location and project root
$scriptPath = $MyInvocation.MyCommand.Path
# Script is expected to be at <project>\tools\cgr\run_mcp_server.ps1
$toolsCgrDir = Split-Path $scriptPath -Parent      # ...\tools\cgr
$toolsDir    = Split-Path $toolsCgrDir -Parent     # ...\tools
$projectRoot = Split-Path $toolsDir -Parent        # <project root>

Write-Stderr "[MCP Wrapper] Setting working directory to: $projectRoot"
Set-Location $projectRoot

# Verify .env exists
$envPath = Join-Path $projectRoot '.env'
if (Test-Path $envPath) {
    Write-Stderr "[MCP Wrapper] Found .env at $envPath"
} else {
    Write-Stderr "[MCP Wrapper] WARNING: .env not found at $envPath"
}

# Launch the actual MCP server
Write-Stderr "[MCP Wrapper] Starting cgr mcp-server..."
& cgr mcp-server
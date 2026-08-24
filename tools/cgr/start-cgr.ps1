# ============================================================================
#  Code-Graph-RAG (cgr) launcher -- Hology 2026
#  ----------------------------------------------------------------------------
#  Usage:
#      .\tools\cgr\start-cgr.ps1            # stack + MCP server (stdio), which
#                                           #   keeps running so Cline can connect
#      .\tools\cgr\start-cgr.ps1 --repl     # stack + interactive console
#  ----------------------------------------------------------------------------
#  Configuration lives in <project>/.env (cgr auto-loads it from the working
#  directory). Put CYPHER_API_KEY / ORCHESTRATOR_API_KEY in that file before
#  asking the agent anything that needs the LLM. Graph indexing alone does not
#  require an API key.
# ============================================================================

# Ensure ALL Write-Host / log messages go to Stderr ([Console]::Error) so Stdout
# remains 100% clean for stdio MCP JSON-RPC messages when cgr mcp-server starts.
function Write-Stderr([string]$Message = "") {
    if ($null -ne $Message) {
        [System.Console]::Error.WriteLine($Message)
    } else {
        [System.Console]::Error.WriteLine("")
    }
}

function Write-Host {
    param(
        [Parameter(ValueFromPipeline=$true)]
        [object]$Object = "",
        [string]$ForegroundColor,
        [string]$BackgroundColor,
        [switch]$NoNewline
    )
    if ($null -ne $Object) {
        [System.Console]::Error.WriteLine($Object.ToString())
    } else {
        [System.Console]::Error.WriteLine("")
    }
}

$here = $MyInvocation.MyCommand.Path
$toolsDir   = Split-Path $here -Parent            # ...\tools\cgr
$toolsRoot  = Split-Path $toolsDir -Parent        # ...\tools
$projectRoot = Split-Path $toolsRoot -Parent      # project root

Write-Host ""
Write-Host "Code-Graph-RAG launcher" -ForegroundColor Cyan
Write-Host "Project root : $projectRoot" -ForegroundColor White

# --- Decide mode -------------------------------------------------------------
$mode = "mcp"
if ($args.Length -gt 0) {
    switch ($args[0].ToLower()) {
        { $_ -eq "--repl" -or $_ -eq "-r" } { $mode = "repl" }
        { $_ -eq "--help" -or $_ -eq "-h" } {
            Write-Host "Usage: .\tools\cgr\start-cgr.ps1 [--repl|--help]" -ForegroundColor Yellow
            exit 0
        }
    }
}

# --- 1. Confirm Docker is reachable ------------------------------------------
Write-Host "Checking Docker engine ..." -ForegroundColor Cyan
$dockerCheck = docker ps 2>&1 | Out-String
if ($LASTEXITCODE -ne 0) {
    Write-Host "Docker is not responding. Start Docker Desktop, then re-run." -ForegroundColor Red
    exit 1
}
Write-Host "Docker OK." -ForegroundColor Green

# --- 2. Bring up the Memgraph + Qdrant stack ---------------------------------
Write-Host "Starting the Code-Graph-RAG stack (Memgraph + Qdrant) ..." -ForegroundColor Cyan
Push-Location $projectRoot
try {
    # daemon up returns non-zero even on success (harmless socket-shutdown noise),
    # so do NOT gate on its exit code - verify reachability via `daemon status`.
    $daemonUpOut = cgr daemon up 2>&1 | Out-String
    if ($daemonUpOut.Trim()) {
        Write-Host $daemonUpOut.Trim()
    }

    $status = cgr daemon status 2>$null | Out-String
    $mgOk  = $status -match "memgraph:.*17447.*reachable=True"
    $qdOk  = $status -match "qdrant:.*6333.*reachable=True"
    if ($status.Trim()) {
        Write-Host $status.Trim()
    }
    if (-not ($mgOk -and $qdOk)) {
        Write-Host "[start-cgr] Stack is not healthy yet (memgraph=$mgOk qdrant=$qdOk)." -ForegroundColor Red
        exit 1
    }
} finally {
    Pop-Location
}

# --- 3. Launch the chosen interface --------------------------------------------
Write-Host ""
if ($mode -eq "repl") {
    Write-Host "Interactive console. Type a question (e.g. 'which classes handle scoring?') or 'exit'." -ForegroundColor Green
    Push-Location $projectRoot
    cgr start --repo-path "$projectRoot"
    Pop-Location
} else {
    Write-Host "MCP server (stdio) is now running." -ForegroundColor Green
    Write-Host "Leave this window open so Cline can talk to it." -ForegroundColor Yellow
    Write-Host "Client transport : stdio" -ForegroundColor Cyan
    Write-Host "Command / Args   : cgr mcp-server" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Note: the MCP toolset requires a configured LLM (uncomment the" -ForegroundColor DarkGray
    Write-Host "provider block + add keys in $projectRoot\.env). Otherwise the server" -ForegroundColor DarkGray
    Write-Host "starts, then exits with 'Failed to initialize CypherGenerator'." -ForegroundColor DarkGray
    Write-Host ""
    Push-Location $projectRoot
    cgr mcp-server
    Pop-Location
}

# 🌟 Code-Graph-RAG Auto-Start + MCP Server Script
# Location: D:\Github\Hology 2026\cgr-data\start-cgr.ps1

# -------------------------------------------------
# 1️⃣ Load .env and configure CGR variables
# -------------------------------------------------
$envFile = "D:\Github\Hology 2026\cgr-data\.env"
if (Test-Path $envFile) {
    $content = Get-Content -Raw $envFile
    $match = [regex]::Match($content, "^GOOGLE_API_KEY=(.+)$", [System.Text.RegularExpressions.RegexOptions]::Multiline)
    if ($match.Success) {
        $apiKey = $match.Groups[1].Value.Trim()
        
        # Set the variables Code-Graph-RAG actually looks for
        $env:CYPHER_PROVIDER = "google"
        $env:CYPHER_MODEL = "gemini-2.5-flash" # or gemini-2.5-pro
        $env:CYPHER_API_KEY = $apiKey
        
        # Optional: Set Orchestrator variables if you want Gemini to handle reasoning/edits too
        $env:ORCHESTRATOR_PROVIDER = "google"
        $env:ORCHESTRATOR_MODEL = "gemini-2.5-pro"
        $env:ORCHESTRATOR_API_KEY = $apiKey

        Write-Host "Google API keys configured for Code-Graph-RAG"
    } else {
        Write-Warning "No GOOGLE_API_KEY= line found in $envFile."
    }
} else {
    Write-Warning ".env file not found at $envFile."
}

# -------------------------------------------------
# 2️⃣ Ensure the three cache files are next to the graph
# -------------------------------------------------
$projectRoot = "D:\Github\Hology 2026"
@(
    ".cgr-hash-cache.json",
    ".cgr-dir-mtimes.json",
    ".cgr-parser-fingerprint"
) | ForEach-Object {
    $src = Join-Path (Split-Path $MyInvocation.MyCommand.Path) $_
    $dst = Join-Path $projectRoot $_
    if (-not (Test-Path $dst)) {
        Copy-Item -Path $src -Destination $dst -Force
        Write-Host "Copied $_ to project root"
    }
}

# -------------------------------------------------
# 3️⃣ Start Docker / Memgraph / Qdrant stack
# -------------------------------------------------
Write-Host "Starting Code-Graph-RAG Docker stack..."
cgr daemon up   

# -------------------------------------------------
# 4️⃣ Start the MCP server (stdio – default, works with Cline)
# -------------------------------------------------
# Add TARGET_REPO_PATH so the MCP server knows which repository to analyze
$env:TARGET_REPO_PATH = $projectRoot

Write-Host "Starting MCP server (stdio). Keep this PowerShell window open; the process will stay running."
Start-Process -FilePath "cgr" -ArgumentList "mcp-server" -NoNewWindow -PassThru

Write-Host "MCP server is now running (stdio)."
Write-Host "Cline (MCP-compatible) can connect using 'Stdio' mode and pointing at the cgr command."
Write-Host "Transport: Stdio"
Write-Host "Command: cgr mcp-server"
Write-Host "Note: Ensure your Cline setup injects these same environment variables if Cline launches the process."

Write-Host ""
Write-Host "🎉 All set! Your Code-Graph-RAG stack is running and ready for Cline to query your Unity codebase."
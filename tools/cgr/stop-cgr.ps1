# ============================================================================
#  Code-Graph-RAG (cgr) stop script -- Hology 2026
#  ----------------------------------------------------------------------------
#  Usage:  .\tools\cgr\stop-cgr.ps1
#  Stops the MCP server / console process and the Memgraph + Qdrant stack.
#  (Standard, non-destructive: the graph data stays in Docker volumes.)
# ============================================================================

Write-Host ""
Write-Host "Stopping Code-Graph-RAG ..." -ForegroundColor Cyan

# Stop the shared stack (Memgraph + Qdrant).  This preserves data volumes.
cgr daemon down 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "daemon down returned an error (often just the shutdown-socket noise)." -ForegroundColor Yellow
}

Write-Host "Stack stopped."
Write-Host "To wipe the graph and rebuild from scratch, run:"
Write-Host "  cgr start --repo-path D:\Github\Hology 2026 --update-graph --clean --yes" -ForegroundColor Yellow
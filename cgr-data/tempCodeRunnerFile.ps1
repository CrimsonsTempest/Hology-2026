# 🛑 Code-Graph-RAG Auto‑Stop Script
# Location: D:\Github\Hology 2026\cgr-data\stop-cgr.ps1

Write-Host "Stopping Code-Graph-RAG stack…"

# 1️⃣ Stop the MCP server
#    If you started it in the same window as start‑cgr.ps1, closing that window will stop it.
#    Otherwise you can force‑kill any lingering cgr processes:
Write-Host "Force‑kill lingering cgr processes:"
Get-Process cgr | Stop-Process -Force -ErrorAction SilentlyContinue

# 2️⃣ Stop the Docker / Memgraph / Qdrant stack
Write-Host "Stopping Docker stack (Memgraph, Qdrant, Lab)."
cgr daemon down   # this will stop and remove the containers; data persists in volumes

Write-Host "Stack fully shut down. Run .\start-cgr.ps1 again when you want to resume."
Write-Host "To completely clean the graph (e.g., before a fresh start), run:"
Write-Host "cgr start --repo-path D:\Github\Hology 2026 --update-graph --clean"
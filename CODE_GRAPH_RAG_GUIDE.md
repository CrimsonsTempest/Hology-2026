# Code-Graph-RAG Integration Guide
## Hology 2026 Unity Project

This guide explains how to start, stop, and use Code-Graph-RAG with your Unity project.

---

## ▶️ Starting Code-Graph-RAG

### 1. Start Docker / Memgraph / Qdrant

```powershell
cgr daemon up
```

Verify: `docker ps` should show `cgr-memgraph-1`, `cgr-qdrant-1`, `cgr-lab-1`.

### 2. Start the Interactive CLI

```powershell
cgr start --repo-path "D:\Github\Hology 2026"
```

You’ll see a REPL prompt. Type natural‑language questions, e.g.:

- `Show me all classes that contain 'Player' in their name`
- `What methods does the UserInputHandler class have?`
- `Find functions related to database operations`

Type `exit` or `quit` to leave the REPL.

### 3. (Optional) MCP Server for Cline / Claude Code

```powershell
# Stdio (default, if Cline supports MCP)
cgr mcp-server

# OR HTTP transport
cgr mcp-server --transport http --port 8080
```

Requires the daemon to be up.

---

## 🛠️ Updating the Graph

After code changes:

```powershell
cgr start --repo-path "D:\Github\Hology 2026" --update-graph
```

Add `--yes` to skip prompts, or `--batch-size 5000` to tune flush size.

---

## 🛑 Stopping Code-Graph-RAG

- **Exit REPL:** `exit` / `quit` / `Ctrl+Z`
- **Stop MCP server:** `Ctrl+C` in its terminal
- **Stop Docker stack:** `cgr daemon down`

---

## 📊 Exporting the Graph

```powershell
cgr export -o "D:\Github\Hology 2026\my_graph.json"
```

Use the Python SDK:

```python
from codebase_rag.graph_loader import load_graph
g = load_graph("D:\Github\Hology 2026\my_graph.json")
print(g.summary())   # total_nodes, total_relationships
```

---

## 🔧 Quick‑Start Checklist

1. Docker Desktop running
2. `cgr daemon up` (once)
3. `cgr start --repo-path "D:\Github\Hology 2026"` → REPL opens
4. Ask a query, e.g. `Show me all classes`
5. When done: `cgr daemon down`

---

*Enjoy querying your Unity codebase with plain English!*
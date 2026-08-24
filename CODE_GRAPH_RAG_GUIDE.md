# Code-Graph-RAG Integration Guide

## Hology 2026 Unity Project

Code-Graph-RAG indexes this Unity codebase into a local knowledge graph
(Memgraph + Qdrant, running in Docker) and lets you query it in plain English
from the `cgr` CLI or an MCP client such as Cline.

---

## Overview

```
<project>
├── .env                 # 👉 your config (edit this one file)
├── .cgrignore           # which paths cgr should skip when indexing
├── tools\cgr\
│   ├── start-cgr.ps1    # start stack + MCP server / console
│   ├── stop-cgr.ps1     # stop the stack
│   └── README.md
└── _cgr_archive\        # old setup, kept for reference only
```

All runtime options come from **`<project>/.env`**, which cgr auto-loads from
the working directory. There is nothing to wire up by hand.

---

## ▶️ Quick start

```powershell
# 1. Start Docker Desktop (ensure it is running), then:
.\tools\cgr\start-cgr.ps1            # stack + MCP server (stdio)
.\tools\cgr\start-cgr.ps1 --repl     # interactive console instead
```

The script starts the Memgraph + Qdrant stack, then (by default) serves the MCP
toolset over stdio. Leave that window open for Cline to connect.

### Manual equivalents

```powershell
cd "D:\Github\Hology 2026"   # so .env is picked up from cwd
cgr daemon up                # start Memgraph + Qdrant
cgr mcp-server               # stdio MCP server (for Cline)
cgr start                    # interactive REPL
```

---

## 🔑 API keys

Indexing the graph works **without** an API key
(`cgr start --update-graph --no-embeddings`). The LLM features (answering
questions, planning edits) need a provider key.

In `<project>/.env` set `CYPHER_API_KEY` and `ORCHESTRATOR_API_KEY`
(or just `GOOGLE_API_KEY` for both). The current `.env` uses `google` as the
provider and Gemini models.

---

## 🛠️ Updating the graph

```powershell
cd "D:\Github\Hology 2026"
cgr start --repo-path "." --update-graph --yes
```

Add `--no-embeddings` to skip semantic embeddings (no key needed). Re-run after
code changes.

---

## 🛑 Stopping

```powershell
.\tools\cgr\stop-cgr.ps1        # stack down (data preserved in Docker volumes)
docker ps                       # confirm cgr-* containers are gone
```

To wipe and rebuild the graph from scratch:

```bash
cd "D:\Github\Hology 2026"
cgr start --repo-path "." --update-graph --clean --yes
```

---

## 📊 Exporting the graph

```bash
cd "D:\Github\Hology 2026"
cgr export -o my_graph.json
```

Read it with Python:

```python
from codebase_rag.graph_loader import load_graph
g = load_graph("my_graph.json")
print(g.summary())
```

---

## 🖥️ Cline MCP setup

Add an MCP server with:

- **Transport:** `stdio`
- **Command:** `cgr`
- **Arguments:** `mcp-server`
- **Working directory:** `D:\Github\Hology 2026`

Starting the server is what the MCP client needs. cgr finds `.env` from the
working directory, sees `TARGET_REPO_PATH=.`, and knows which repo to use.

---

## 🐛 Port note for this machine

Windows reserves TCP ports **6920–8019** (Hyper-V/WSL), which includes
Memgraph's defaults `7687` (Bolt) and `7444` (HTTP). This project therefore
remaps them in `.env`:

- `MEMGRAPH_PORT=17447`
- `MEMGRAPH_HTTP_PORT=17444`

The same values are set in `~/.cgr/.env` so Docker Compose also publishes the
right ports. Qdrant (`6333`/`6334`) and Memgraph Lab (`3000`) are outside the
reserved band and keep their defaults.

---

## 🛑 Clearing everything

```powershell
# optional: fully reset
.\tools\cgr\stop-cgr.ps1
rm -rf _cgr_archive        # if you no longer want the old setup
```

*Enjoy querying your Unity codebase with plain English!*
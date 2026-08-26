# Code-Graph-RAG Integration Guide

## Hology 2026 Unity Project

> **Status: ✅ WORKING & VERIFIED** (last checked 2026-08-25)
>
> Stack healthy · Graph indexed · MCP server tested end-to-end
> (handshake, `tools/list`, live `query_code_graph` all pass)

Code-Graph-RAG (`cgr` v0.0.670) indexes this Unity codebase into a local
knowledge graph (**Memgraph + Qdrant**, running in Docker) and lets you query it
in plain English from the `cgr` CLI or an MCP client such as Cline.

---

## Overview

```
<project>
├── .env                 # 👉 your config + API keys (edit this one file)
├── .cgrignore           # which paths cgr skips when indexing
├── tools\cgr\
│   ├── start-cgr.ps1    # start Docker (if needed) + stack + MCP server / REPL
│   └── stop-cgr.ps1     # stop the stack (data preserved)
└── _cgr_archive\        # old setup, kept for reference only
```

All runtime options come from **`<project>/.env`**, which cgr auto-loads from
the working directory. Nothing to wire up by hand.

**Current indexed state:** project `Hology_2026__ddda6393`
(818 nodes / 1,181 relationships: 338 methods, 45 classes, 313 files…).

---

## ▶️ Quick start (recommended)

```powershell
cd "D:\Github\Hology 2026"
.\tools\cgr\start-cgr.ps1            # stack + MCP server (stdio), keep window open
.\tools\cgr\start-cgr.ps1 --repl     # interactive console instead
.\tools\cgr\stop-cgr.ps1             # when done
```

The launcher automatically:

1. Starts **Docker Desktop** if it isn't running (waits up to 2 min).
2. Brings up the **Memgraph + Qdrant stack**.
3. Polls until both are reachable (up to 90 s — Memgraph is slow on first load).
4. Serves the **MCP server over stdio** (all its own output goes to stderr so
   stdout stays clean JSON-RPC).

---

## 🖥️ Using it from Cline

Already registered in Cline's MCP settings (`cline_mcp_settings.json`) as
**`code-graph-rag`**, pointing at `tools\cgr\start-cgr.ps1`. When a cgr tool is
needed, Cline spawns the whole stack automatically — you normally don't need a
terminal at all. Just ask things like:

> *"Use code-graph-rag to find which classes handle player health."*

Read-only tools are auto-approved; destructive ones (`wipe_database`,
`delete_project`, `write_file`, …) will ask first.

### Available MCP tools (16)

| Tool | Purpose |
| --- | --- |
| `query_code_graph` | Ask the graph a question in plain English (LLM → Cypher) |
| `semantic_search` | Find functions by describing their purpose (needs embeddings) |
| `ask_agent` | Full RAG pipeline for architecture-level questions |
| `get_code_snippet` | Fetch source of a class/method by qualified name |
| `read_file` / `list_directory` | Read project files through the server |
| `write_file` / `surgical_replace_code` | Edit files via the server |
| `index_repository` / `update_repository` | Full rebuild / incremental re-index |
| `list_projects` / `delete_project` / `wipe_database` | Manage graph contents |
| `flow_verdict` | Source-to-sink data-flow reachability check |
| `explain_traceback` / `rank_root_causes` | Ground a Python traceback in the graph |

---

## 🛠️ Manual setup (step by step, on the terminal)

Always run from the project root — `.env` is loaded from the **working directory**.

```powershell
# 0. Make sure Docker Desktop is running
Start-Process "C:\Program Files\Docker\Docker\Docker Desktop.exe"

# 1. Go to the project root
cd "D:\Github\Hology 2026"

# 2. Start the database stack (Memgraph + Qdrant containers)
cgr daemon up

# 3. Verify BOTH are reachable
cgr daemon status
#   state:    running
#   memgraph: localhost:17447 (reachable=True)   <-- must be True
#   qdrant:   127.0.0.1:6333  (reachable=True)   <-- must be True
# (Memgraph can take ~30–60 s to become reachable after a cold start.)

# 4a. Serve the MCP server over stdio (for an MCP client)
cgr mcp-server
#     It sits silently waiting — that's normal; it speaks JSON-RPC on stdio.
#     Keep this window open while the client is connected.

# --- OR ---

# 4b. Interactive chat console instead
cgr start --repo-path "."
```

Other useful commands:

```powershell
cgr stats                # node/relationship counts in the graph
cgr doctor               # dependency & config health check
cgr status               # stack state + last sync per project
cgr export -o my_graph.json   # dump the graph to JSON
```

### Updating the index after code changes

```powershell
cd "D:\Github\Hology 2026"
cgr start --repo-path "." --update-graph --yes                    # full rebuild incl. embeddings
cgr start --repo-path "." --update-graph --no-embeddings --yes    # key-free variant
```

Or just call the `update_repository` MCP tool from Cline.

### Stopping

```powershell
.\tools\cgr\stop-cgr.ps1     # or: cgr daemon down  (data preserved in Docker volumes)
docker ps                    # confirm cgr-* containers are gone
```

---

## 🔑 API keys (`.env`)

LLM features need keys; pure indexing works without them (`--no-embeddings`).

Current config — **both roles verified working**:

```ini
CYPHER_PROVIDER=google
CYPHER_MODEL=gemma-4-26b-a4b-it
CYPHER_API_KEY=<set>

ORCHESTRATOR_PROVIDER=google
ORCHESTRATOR_MODEL=gemini-3.5-flash-lite
ORCHESTRATOR_API_KEY=<set>
```

⚠️ Do **not** add extra settings like `GOOGLE_API_KEY` to `.env`: this cgr
version forbids unknown settings fields and the whole CLI crashes at startup.

---

## ⚙️ Configuration reference (`.env`)

| Variable | Value here | Purpose |
| --- | --- | --- |
| `MEMGRAPH_PORT` | `17447` | Bolt port remap (see port note below) |
| `MEMGRAPH_HTTP_PORT` | `17444` | Memgraph HTTP remap |
| `TARGET_REPO_PATH` | `.` | Repo the MCP server operates on |
| `CYPHER_PROVIDER` / `MODEL` / `API_KEY` | google / gemma… / set | Graph-query model |
| `ORCHESTRATOR_PROVIDER` / `MODEL` / `API_KEY` | google / gemini… / set | Planning/answering model |

The same port values must exist in `~\.cgr\.env` so the docker-compose file
inside cgr publishes the right ports (already configured).

### 🐛 Port note for this machine

Windows reserves TCP ports **6920–8019** (Hyper-V/WSL), which includes
Memgraph's defaults `7687` (Bolt) and `7444` (HTTP). This project therefore
remaps them in `.env`. Qdrant (`6333`/`6334`) and Memgraph Lab (`3000`) are
outside the reserved band and keep their defaults.

---

## 🔧 Troubleshooting (issues found & fixed on this machine)

| Symptom | Cause | Fix |
| --- | --- | --- |
| `UnicodeEncodeError: 'charmap' codec can't encode character '\u2713'` (e.g. `cgr doctor` crashes) | Windows console codepage cp1252 vs Unicode glyphs in rich output | `PYTHONUTF8=1` is set user-wide + in launcher/Cline env. If it ever recurs: `$env:PYTHONUTF8='1'` before running cgr |
| `daemon status` shows `state: partial` / memgraph `reachable=False` right after start | Memgraph loads query modules (PyTorch) for ~30–60 s on cold start | Wait and re-check; the launcher now polls up to 90 s automatically |
| `docker ps` → "cannot find pipe dockerDesktopLinuxEngine" | Docker Desktop not started | Launcher now auto-starts it; or run it manually and wait ~30 s |
| MCP client sees garbage on stdout / protocol errors | Anything writing to stdout of `cgr mcp-server` | Use `tools\cgr\start-cgr.ps1`, which redirects all banners to stderr |
| `Failed to initialize CypherGenerator` on server start | Missing/empty LLM key in `.env` | Keys are set and verified — only relevant if `.env` gets wiped |
| Graph answers look stale | Code changed since last index | Re-run update command above, or use the `update_repository` tool |
| "Fail to shutdown socket: Socket is not connected." on exit | Harmless cgr shutdown noise | Ignore — data is already flushed |

Full reset (wipes graph data):

```powershell
.\tools\cgr\stop-cgr.ps1
cgr start --repo-path "." --update-graph --clean --yes
```

---

## ✅ Verification checklist (how we know it works)

Run these any time to confirm health:

```powershell
cd "D:\Github\Hology 2026"
$env:PYTHONUTF8 = '1'
cgr daemon status      # both reachable=True
cgr stats              # ~818 nodes / ~1181 relationships
cgr doctor             # expect ~6/8 (Gemini/OpenAI key warnings are OK — we use google provider)
```

Expected live MCP result: `initialize` handshake returns
`"serverInfo": {"name": "code-graph-rag", ...}`, `tools/list` returns **16
tools**, and `query_code_graph` ("List all class names") returns real classes
from this repo (`KeyboardController`, `LifeController`, `MainMenuScript`,
`PlayerStatsDataManager`, …).

*Enjoy querying your Unity codebase with plain English!*


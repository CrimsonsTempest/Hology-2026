# Code-Graph-RAG (cgr) — project tooling

Ships a local knowledge-graph of this Unity codebase that you can query in plain
English. Everything is configured through **`<project>/.env`** — cgr reads it
from the working directory, so you only ever edit one file.

## Quick start

```powershell
# 1. Stack + MCP server (stdio) — keep this window open for Cline
.\tools\cgr\start-cgr.ps1

# 2. Or interactive console
.\tools\cgr\start-cgr.ps1 --repl

# 3. When done
.\tools\cgr\stop-cgr.ps1
```

## Configuration (`<project>/.env`)

| Variable               | Purpose                                                        |
| ---------------------- | -------------------------------------------------------------- |
| `MEMGRAPH_PORT`        | Memgraph Bolt (remapped: default 7687 is blocked on this PC)   |
| `MEMGRAPH_HTTP_PORT`   | Memgraph HTTP (remapped: 7444 blocked)                         |
| `TARGET_REPO_PATH`     | Repo the MCP server should work on                            |
| `CYPHER_PROVIDER`      | Provider for graph-query model (e.g. `google`)                 |
| `CYPHER_MODEL`         | Model that generates Cypher                                    |
| `CYPHER_API_KEY`       | API key for the cypher role                                    |
| `ORCHESTRATOR_PROVIDER`| Provider for the planning/answering model                      |
| `ORCHESTRATOR_MODEL`   | Model used by the agent                                        |
| `ORCHESTRATOR_API_KEY` | API key for the orchestrator role                              |

> **Only the LLM features need a key.** Indexing the graph (`--update-graph
> --no-embeddings`) works without one.

> If you prefer one key for everything, also set `GOOGLE_API_KEY` in the same
> `.env`.

## Notes

- **Ports:** Windows reserves 6920–8019 on this machine, which includes
  Memgraph's defaults (7687, 7444). The port remap lives in `.env`
  (`MEMGRAPH_PORT=17447`, `MEMGRAPH_HTTP_PORT=17444`) and in
  `~/.cgr/.env` (so `docker compose` inside cgr publishes the right ports).
- **Ignore rules:** `<project>/.cgrignore` excludes Unity/Library/Temp/PNG etc.
- **Cline:** configure an MCP server with transport `stdio`, command `cgr`,
  args `mcp-server`, and working directory = project root (so `.env` is found).
- Archive of the old setup: `_cgr_archive/`.
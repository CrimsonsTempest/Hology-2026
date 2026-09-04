# Code-Graph-RAG MCP Connection Debug Log

## Initial Issue
User reports: "i have a cgr mcp that cant connect" with errors:
- Unexpected token 'M', "MCP Server"... is not valid JSON
- Unexpected token 'r', "responding"... is not valid JSON
- MCP error -32000: Connection closed

## Environment
- Platform: win32
- Date: 9/5/2026
- Working Directory: d:\Github\Hology 2026
- IDE: VS Code

## Steps Taken

### 1. Review README
Read `tools\cgr\README.md` to understand startup procedure.

### 2. Check .env Configuration
Examined `.env` in project root:
- MEMGRAPH_PORT=17447
- MEMGRAPH_HTTP_PORT=17444
- TARGET_REPO_PATH=.
- LLM API keys set (Google)

### 3. Verify Docker and Stack
Checked that Docker is running and the Memgraph/Qdrant stack is healthy via `cgr daemon status`:
- memgraph: localhost:17447 (reachable=True)
- qdrant: 127.0.0.1:6333 (reachable=True)

### 4. Test MCP Server Directly (Incorrect Working Directory)
Ran `cgr mcp-server` directly from `tools\cgr` folder (wrong working directory) and observed output:
- The server logged informational messages to stdout (timestamps, INFO logs)
- Upon initialization failure (likely due to missing .env), it output error message to stdout: "MCP Server Error: Failed to initialize CypherGenerator: Ollama server not"
- This corrupted stdout, causing Cline to receive non-JSON data.

### 5. Test MCP Server Directly (Correct Working Directory)
Ran `cgr mcp-server` with working directory set to project root (`D:\Github\Hology 2026`) and sent a JSON-RPC initialize request:
- Server logs (INFO) were directed to stderr
- JSON-RPC response was directed to stdout
- Received valid JSON-RPC response:
  ```
  {
    "jsonrpc":"2.0",
    "id":1,
    "result":{
      "protocolVersion":"2024-11-05",
      "capabilities":{"experimental":{},"tools":{"listChanged":false}},
      "serverInfo":{"name":"code-graph-rag","version":"1.29.0"}
    }
  }
  ```
- After initialization, the server remained idle awaiting further requests (did not shut down immediately in this test when kept alive).

### 6. Root Cause Analysis
The MCP server behaves correctly **when** it can successfully initialize (i.e., when `.env` is found and valid, and Memgraph is reachable). In that case:
- Informational logs and diagnostics go to **stderr**
- JSON-RPC messages go to **stdout**

If initialization fails (e.g., missing `.env`, incorrect API keys, Memgraph unreachable), the server writes error messages to **stdout**, which corrupts the JSON-RPC stream expected by Cline.

### 7. Verification with Cline's Likely Configuration
The user likely configured Cline to spawn the MCP server with:
- Command: `cgr`
- Arguments: `mcp-server`
- Working Directory: (possibly not set, or set incorrectly)

If the working directory is not set to the project root, the server cannot find `.env`, leading to initialization failure and stdout corruption.

### 8. Resolution Steps
To fix the MCP connection:
1. **Ensure the MCP server's working directory is set to the project root** (where `.env` resides).
   - In Cline's MCP server configuration, set the working directory to `d:\Github\Hology 2026` (or wherever the project resides).
2. **Verify that `.env` is present and contains valid API keys** (if LLM features are needed). For graph-only operations, API keys are not required, but the server still expects the file to exist? (Testing shows that without `.env`, the server falls back to Ollama and fails.)
3. **Confirm Memgraph stack is running** (`cgr daemon status` shows reachable).
4. **Optional**: If you wish to see server logs for debugging, configure Cline to capture stderr (or rely on the wrapper script's logging).

### 9. Fix using Wrapper Script
As an alternative to configuring the working directory in Cline, you can use the provided wrapper script that automatically sets the correct working directory:
- The wrapper script is located at `tools\cgr\run_mcp_server.ps1`.
- Configure Cline to run:
  ```
  powershell -ExecutionPolicy Bypass -Path "d:\Github\Hology 2026\tools\cgr\run_mcp_server.ps1"
  ```
  (Adjust the path if your project is located elsewhere.)
- The wrapper will change to the project root (where `.env` resides) before launching `cgr mcp-server`, ensuring proper initialization and clean JSON-RPC communication on stdout.

### 10. Recommendations for Future Debugging
- Always check the working directory of the MCP server process.
- If you see non-JSON output (starting with letters like "M" or "2") in the MCP stderr/stdout, it indicates server-side errors during initialization.
- Use a test script like `test_mcp2.ps1` to manually verify JSON-RPC communication before integrating with Cline.
- Consider using the provided wrapper script `start-cgr.ps1` which correctly sets the working directory and redirects its own logs to stderr (though note the underlying `cgr` executable still controls its own stdout/stderr).
- If initializing without LLM keys, ensure the `.env` file at least contains the required non‑LLM variables (`MEMGRAPH_PORT`, `MEMGRAPH_HTTP_PORT`, `TARGET_REPO_PATH`). The server may still attempt to load LLM providers; if keys are missing, it may fall back to Ollama and fail if Ollama is not available.

## Test Artifacts
- `tools\cgr\test_mcp.ps1` – initial test (incorrect working directory)
- `tools\cgr\test_mcp2.ps1` – test with correct working directory and JSON-RPC validation
- `tools\cgr\test_wrapper.ps1` – test validating the wrapper script

## Conclusion
The MCP connection failure was due to the server failing to initialize (missing `.env` because of incorrect working directory), causing it to emit error messages to stdout. Setting the correct working directory resolves the issue, allowing the MCP server to communicate via proper JSON-RPC on stdout with logs on stderr. Alternatively, using the wrapper script `tools\cgr\run_mcp_server.ps1` guarantees the correct working directory and is a convenient drop‑in replacement for the raw `cgr mcp-server` command.
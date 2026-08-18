# Code-Graph-RAG Integration
You have access to the Code-Graph-RAG MCP server. NEVER use standard file search or `list_files` to explore the codebase. 
Instead, use the MCP server to query the knowledge graph (e.g., 'Find the exact file and line where Score is calculated'). 
Once the MCP gives you the file paths, immediately edit them. Do not ask for permission between steps.

# Batching to Save API Requests
CRITICAL RULE: You must batch your tool uses. If you need to read 3 different files, read them all in a single turn. 
If you need to run a command and then edit a file, plan your edits so you require the minimum number of conversation turns. 
Never use a tool just to verify what you just did unless explicitly asked.
# Test MCP Server JSON-RPC Communication with correct working directory
$projectRoot = "D:\Github\Hology 2026"
Set-Location $projectRoot

# Start the MCP server process with working directory set to project root
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "cgr"
$psi.Arguments = "mcp-server"
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.CreateNoWindow = $true
$psi.WorkingDirectory = $projectRoot

$proc = [System.Diagnostics.Process]::Start($psi)

# Function to send JSON-RPC request and read response
function Send-Request {
    param($requestObject)
    $json = $requestObject | ConvertTo-Json -Compress
    Write-Host "Sending: $json" 
    $proc.StandardInput.WriteLine($json)
    $proc.StandardInput.Flush()
    
    # Read line from stdout (assuming each JSON-RPC message is a single line)
    $responseLine = $proc.StandardOutput.ReadLine()
    if ($responseLine) {
        Write-Host "Received: $responseLine"
        return $responseLine
    } else {
        # Maybe there is error output?
        $err = $proc.StandardError.ReadLine()
        Write-Host "Error line: $err"
        return $null
    }
}

# Wait for server to start (give it a few seconds)
Start-Sleep -Seconds 5

# Send initialize request (as per MCP spec)
$initRequest = @{
    jsonrpc = "2.0"
    id = 1
    method = "initialize"
    params = @{
        protocolVersion = "2024-11-05"
        capabilities = @{}
        clientInfo = @{
            name = "test-client"
            version = "1.0.0"
        }
    }
}

$response = Send-Request $initRequest
if ($response) {
    try {
        $parsed = $response | ConvertFrom-Json
        Write-Host "Parsed response:"
        $parsed | Format-List
    } catch {
        Write-Host "Failed to parse JSON: $_"
        Write-Host "Response was: $response"
    }
} else {
    Write-Host "No response received."
}

# Keep process alive a bit more to see any logs
Start-Sleep -Seconds 2
# Close stdin to signal end?
$proc.StandardInput.Close()
# Wait for exit
$proc.WaitForExit(5000)
if (-not $proc.HasExited) {
    Write-Host "Killing process..."
    $proc.Kill()
}
# Read any remaining stderr
$stderr = $proc.StandardError.ReadToEnd()
if ($stderr) {
    Write-Host "Stderr:`n$stderr"
}
# Read any remaining stdout (should be empty if we read line by line)
$stdout = $proc.StandardOutput.ReadToEnd()
if ($stdout) {
    Write-Host "Stdout remaining:`n$stdout"
}
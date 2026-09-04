# Test wrapper script JSON-RPC communication
$projectRoot = "D:\Github\Hology 2026"
Set-Location $projectRoot

$wrapper = Join-Path $projectRoot 'tools\cgr\run_mcp_server.ps1'

# Start the wrapper process
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "powershell"
$psi.Arguments = "-ExecutionPolicy Bypass -File `"$wrapper`""
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$psi.CreateNoWindow = $true

$proc = [System.Diagnostics.Process]::Start($psi)

function Send-Request {
    param($requestObject)
    $json = $requestObject | ConvertTo-Json -Compress
    Write-Host "Sending: $json"
    $proc.StandardInput.WriteLine($json)
    $proc.StandardInput.Flush()
    $responseLine = $proc.StandardOutput.ReadLine()
    if ($responseLine) {
        Write-Host "Received: $responseLine"
        return $responseLine
    } else {
        $err = $proc.StandardError.ReadLine()
        Write-Host "Error line: $err"
        return $null
    }
}

# Wait a bit for server to start
Start-Sleep -Seconds 5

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
        Write-Host "Response: $response"
    }
} else {
    Write-Host "No response received."
}

Start-Sleep -Seconds 2
$proc.StandardInput.Close()
$proc.WaitForExit(5000)
if (-not $proc.HasExited) {
    Write-Host "Killing process..."
    $proc.Kill()
}
$stderr = $proc.StandardError.ReadToEnd()
if ($stderr) {
    Write-Host "Stderr:`n$stderr"
}
$stdout = $proc.StandardOutput.ReadToEnd()
if ($stdout) {
    Write-Host "Stdout remaining:`n$stdout"
}
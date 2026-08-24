$proc = Start-Process powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','"d:\Github\Hology 2026\tools\cgr\start-cgr.ps1"' -NoNewWindow -PassThru -RedirectStandardOutput 'd:\Github\Hology 2026\test_stdout.log' -RedirectStandardError 'd:\Github\Hology 2026\test_stderr.log'
Start-Sleep -Seconds 8
if ($proc.HasExited -eq $false) {
    Stop-Process -Id $proc.Id -Force
}


[Console]::InputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$raw = [Console]::In.ReadToEnd()
if ([string]::IsNullOrWhiteSpace($raw)) {
    Write-Output '{"decision":"stop"}'
    exit 0
}

try {
    $payload = $raw | ConvertFrom-Json
} catch {
    Write-Output '{"decision":"stop"}'
    exit 0
}

# 무한 루프 방지: 이미 Stop 훅으로 1회 재진입했거나 정상 종료가 아니면 바로 종료 허용
if ($payload.continuationActive -eq $true -or $payload.terminationReason -ne "NO_TOOL_CALL") {
    Write-Output '{"decision":"stop"}'
    exit 0
}

$cwd = if ($payload.cwd) { [string]$payload.cwd } else { (Resolve-Path "..").Path }

# Unity가 생성한 csproj 중 존재하는 프로젝트를 순서대로 탐색
$candidates = @(
    (Join-Path $cwd "ProjectCard.Runtime.csproj"),
    (Join-Path $cwd "Assembly-CSharp.csproj")
)
$targetProj = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $targetProj -or -not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Output '{"decision":"stop"}'
    exit 0
}

$buildOut = & dotnet build $targetProj -v quiet --nologo 2>&1
if ($LASTEXITCODE -ne 0) {
    $summary = ($buildOut | Select-Object -First 15) -join "`n"
    @{
        decision = "continue"
        reason   = "C# 컴파일 오류가 감지되었습니다 ($targetProj). 오류를 수정한 뒤 다시 확인하세요:`n$summary"
    } | ConvertTo-Json -Compress
    exit 0
}

Write-Output '{"decision":"stop"}'
exit 0

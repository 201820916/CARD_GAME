[Console]::InputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$raw = [Console]::In.ReadToEnd()
if ([string]::IsNullOrWhiteSpace($raw)) {
    Write-Output '{"decision":"allow"}'
    exit 0
}

try {
    $payload = $raw | ConvertFrom-Json
} catch {
    Write-Output '{"decision":"allow"}'
    exit 0
}

$toolName = $payload.toolCall.name
$argsObj = $payload.toolCall.args

function Emit-Decision([string]$decision, [string]$reason = "") {
    if ([string]::IsNullOrEmpty($reason)) {
        @{ decision = $decision } | ConvertTo-Json -Compress
    } else {
        @{ decision = $decision; reason = $reason } | ConvertTo-Json -Compress
    }
    exit 0
}

if ($toolName -eq "write_file" -or $toolName -eq "edit_file") {
    $path = ""
    if ($argsObj.Path) { $path = [string]$argsObj.Path }
    elseif ($argsObj.TargetFile) { $path = [string]$argsObj.TargetFile }

    $norm = ($path -replace '\\', '/').ToLowerInvariant()

    # 1. 절대 금지 경로 차단 (Deny)
    if ($norm -match '/(library|logs|usersettings|temp)/' -or $norm -match '/assets/plugins/') {
        Emit-Decision "deny" "AGENTS.md 규칙 위반: Library, Logs, UserSettings, Temp, Assets/Plugins 내부 파일은 수정할 수 없습니다. ($path)"
    }
    if ($norm -match '\.meta$') {
        Emit-Decision "deny" "AGENTS.md 규칙 위반: .meta 파일은 임의로 수정할 수 없습니다. ($path)"
    }

    # 2. 승인 필요 경로 (Ask)
    if ($norm -match '/packages/manifest\.json$' -or $norm -match '/projectsettings/') {
        Emit-Decision "ask" "Packages/manifest.json 또는 ProjectSettings 수정은 사용자 승인이 필요합니다. ($path)"
    }

    Emit-Decision "allow"
}

if ($toolName -eq "run_command") {
    $cmd = ""
    if ($argsObj.CommandLine) { $cmd = [string]$argsObj.CommandLine }
    $lower = $cmd.ToLowerInvariant()

    # 1. 파괴적 명령어 원천 차단 (Deny)
    if ($lower -match 'git\s+push\s+.*(--force|-f)\b' -or $lower -match 'git\s+reset\s+--hard') {
        Emit-Decision "deny" "위험 명령어 차단: 강제 푸시(git push --force) 및 git reset --hard는 금지되어 있습니다."
    }
    if ($lower -match '(remove-item|rm|del|erase)\s+.*\.meta\b') {
        Emit-Decision "deny" "AGENTS.md 규칙 위반: .meta 파일 삭제 명령은 차단됩니다."
    }
    if ($lower -match '(remove-item|rm|del|rmdir)\s+.*(projectsettings|assets[/\\]plugins)') {
        Emit-Decision "deny" "AGENTS.md 규칙 위반: ProjectSettings 또는 Assets/Plugins 삭제는 금지되어 있습니다."
    }

    # 2. 안전한 조회/빌드 명령 자동 허용 (Allow)
    if ($lower -match '^\s*(dotnet\s+build|git\s+status|git\s+diff|git\s+log|get-childitem|dir|ls)\b') {
        Emit-Decision "allow"
    }

    # 3. 그 외 쉘 명령은 사용자 확인 (Ask)
    Emit-Decision "ask" "쉘 명령 실행 전 확인이 필요합니다."
}

Emit-Decision "allow"

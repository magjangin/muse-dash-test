# 모드 소스(.cs) 파일마다 docs/architecture/CODE_REFERENCE.md에 이름이 한 번이라도 나오고,
# README.md / AGENTS.md / CHANGELOG.md / docs/**/*.md 의 상대 마크다운 링크가 모두 실제 파일을 가리키는지 확인합니다.
# (CI "Logic Tests" 워크플로에서 실행)
#
# 왜: 2026-11-25 감사 9차에서 모드 소스 161개 중 73개가 레퍼런스 문서에 한 번도 나오지 않았습니다.
# 문서는 파일이 생길 때마다 손으로 따라가야 했고, 아무도 확인하지 않아 절반 가까이가 빠진 채 남았습니다.
#
# 사용: .\tools\check-code-reference.ps1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$sourceRoot = Join-Path $root 'muse dash test'
$codeRefPath = Join-Path $root 'docs/architecture/CODE_REFERENCE.md'

if (-not (Test-Path -LiteralPath $codeRefPath -PathType Leaf)) {
    Write-Host "CODE_REFERENCE.md 파일을 찾을 수 없습니다: $codeRefPath" -ForegroundColor Red
    exit 1
}

$docText = Get-Content -LiteralPath $codeRefPath -Raw -Encoding utf8

# 파일명(.cs 포함) 단위로 대조합니다. 확장자를 뺀 부분 문자열로만 찾으면 CustomTagPatches.cs 가
# CustomTagPatches.Album.cs 에, MusicInfoWrapper.cs 가 MusicInfoWrapper.listIndex 에 묻혀 누락됩니다.
$missing = Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter '*.cs' -File |
    Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } |
    ForEach-Object { $_.Name } |
    Where-Object {
        $escaped = [regex]::Escape($_)
        $docText -notmatch "(?<![A-Za-z0-9_.])$escaped(?![A-Za-z0-9_])"
    } |
    Sort-Object -Unique

if ($missing) {
    Write-Host "CODE_REFERENCE.md에 없는 소스 파일 $($missing.Count)개:" -ForegroundColor Red
    $missing | ForEach-Object { Write-Host "  - $_" }
    Write-Host "docs/architecture/CODE_REFERENCE.md의 '12. 전체 파일 지도'에 한 줄씩 추가하십시오."
    exit 1
}

# 역방향 검사: §12 전체 파일 지도에 적힌 *.cs 파일명이 실제 디스크('muse dash test' 아래)에 모두 존재하는지 확인
$actualNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
Get-ChildItem -LiteralPath $sourceRoot -Recurse -Filter '*.cs' -File |
    Where-Object { $_.FullName -notmatch '[\\/](obj|bin)[\\/]' } |
    ForEach-Object { [void]$actualNames.Add($_.Name) }

$section12Pattern = '(?ms)^##\s*12\.\s*전체 파일 지도.*?(?=^##\s|\z)'
if ($docText -match $section12Pattern) {
    $sec12 = $Matches[0]
    $ghosts = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::Ordinal)
    foreach ($m in [regex]::Matches($sec12, '`([A-Za-z0-9_.-]+\.cs)`')) {
        $docFileName = $m.Groups[1].Value
        if (-not $actualNames.Contains($docFileName)) {
            [void]$ghosts.Add($docFileName)
        }
    }
    if ($ghosts.Count -gt 0) {
        Write-Host "CODE_REFERENCE.md §12에 적혀 있으나 디스크에 없는 유령 파일 $($ghosts.Count)개:" -ForegroundColor Red
        $ghosts | Sort-Object | ForEach-Object { Write-Host "  - $_" }
        Write-Host "삭제·이름변경된 항목을 docs/architecture/CODE_REFERENCE.md §12에서 정리하십시오."
        exit 1
    }
}
else {
    Write-Host "CODE_REFERENCE.md에서 '## 12. 전체 파일 지도' 섹션을 찾지 못해 역방향 검사를 수행할 수 없습니다." -ForegroundColor Red
    exit 1
}

Write-Host "CODE_REFERENCE 대조 통과: 모든 소스 파일이 문서에 있으며 유령 항목도 없습니다." -ForegroundColor Green

# README.md, AGENTS.md, CHANGELOG.md, docs/**/*.md 상대 링크 무결성 검증
$markdownFiles = @()
foreach ($topName in @('README.md', 'AGENTS.md', 'CHANGELOG.md')) {
    $topPath = Join-Path $root $topName
    if (Test-Path -LiteralPath $topPath -PathType Leaf) {
        $markdownFiles += Get-Item -LiteralPath $topPath
    }
}
$docsDir = Join-Path $root 'docs'
if (Test-Path -LiteralPath $docsDir -PathType Container) {
    $markdownFiles += Get-ChildItem -LiteralPath $docsDir -Recurse -Filter '*.md' -File
}

$brokenLinks = New-Object System.Collections.Generic.List[string]
$linkRegex = [regex]'\[[^\]]*\]\(([^)\r\n]+)\)'

foreach ($md in $markdownFiles) {
    $lines = Get-Content -LiteralPath $md.FullName -Encoding utf8
    $inFence = $false
    $lineNo = 0
    $relFile = $md.FullName.Substring($root.Length).TrimStart('\', '/')

    foreach ($line in $lines) {
        $lineNo++
        $trimmed = $line.TrimStart()
        if ($trimmed.StartsWith('```') -or $trimmed.StartsWith('~~~')) {
            $inFence = -not $inFence
            continue
        }
        if ($inFence) { continue }

        # 인라인 코드(`...`) 안의 예시 문법은 링크 검증에서 제외
        $sanitized = [regex]::Replace($line, '`[^`]*`', '')
        foreach ($m in $linkRegex.Matches($sanitized)) {
            $rawTarget = $m.Groups[1].Value.Trim()
            if ([string]::IsNullOrWhiteSpace($rawTarget)) { continue }

            $cleanTarget = ($rawTarget -replace '\s+["''].*$', '').Trim('<', '>')
            if ($cleanTarget.StartsWith('#')) { continue }
            if ($cleanTarget -match '^(?i)(https?|mailto|file|javascript):') { continue }

            $pathOnly = ($cleanTarget -split '#', 2)[0]
            if ([string]::IsNullOrWhiteSpace($pathOnly)) { continue }

            try {
                $decoded = [System.Uri]::UnescapeDataString($pathOnly)
            }
            catch {
                $decoded = $pathOnly
            }

            $resolved = if ($decoded.StartsWith('/') -or $decoded.StartsWith('\')) {
                Join-Path $root $decoded.TrimStart('/', '\')
            } else {
                Join-Path $md.DirectoryName $decoded
            }

            if (-not (Test-Path -LiteralPath $resolved)) {
                $brokenLinks.Add("${relFile}:${lineNo} -> $cleanTarget")
            }
        }
    }
}

if ($brokenLinks.Count -gt 0) {
    Write-Host "문서 내 깨진 상대 링크 $($brokenLinks.Count)건:" -ForegroundColor Red
    $brokenLinks | ForEach-Object { Write-Host "  - $_" }
    exit 1
}

Write-Host "문서 링크 검증 통과: $($markdownFiles.Count)개 마크다운 파일의 상대 링크가 모두 유효합니다." -ForegroundColor Green
exit 0

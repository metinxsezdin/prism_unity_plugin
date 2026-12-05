# Where Prism is installed (dot-source this file). Same order as Unity/Scripts/prism_root.py:
# PRISM_ROOT, then the newest "C:\Program Files\Prism Pipeline\v<x.y.z>" (Prism 2.1.4+ installer; team: 2.1.4.3),
# then the old "C:\Program Files\Prism2".
function Find-PrismRoot {
    if ($env:PRISM_ROOT) { return $env:PRISM_ROOT }
    $base = Join-Path $env:ProgramFiles "Prism Pipeline"
    $best = Get-ChildItem $base -Directory -Filter "v*" -ErrorAction SilentlyContinue |
        Where-Object { Test-Path (Join-Path $_.FullName "Scripts\PrismCore.py") } |
        Sort-Object { [version]($_.Name.Substring(1)) } -Descending | Select-Object -First 1
    if ($best) { return $best.FullName }
    return "C:\Program Files\Prism2"
}

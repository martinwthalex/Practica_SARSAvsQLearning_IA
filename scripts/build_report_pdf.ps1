# Genera las figuras, el HTML y el PDF final de la memoria.
$ErrorActionPreference = "Stop"

$projectRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$chrome = "C:\Program Files\Google\Chrome\Application\chrome.exe"

if (-not (Test-Path $chrome)) {
    throw "No se ha encontrado Chrome en $chrome"
}

Push-Location $projectRoot
try {
    python scripts\generate_report_figures.py
    python scripts\build_report_html.py

    $html = (Resolve-Path .\report\memoria.html).Path.Replace('\', '/')
    $pdf = Join-Path (Resolve-Path .\report).Path "memoria.pdf"

    & $chrome `
        --headless `
        --disable-gpu `
        --no-sandbox `
        --no-pdf-header-footer `
        --print-to-pdf="$pdf" `
        "file:///$html"

    python scripts\stamp_pdf_page_numbers.py
}
finally {
    Pop-Location
}

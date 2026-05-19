import html
import re
from pathlib import Path


# Raíz del proyecto para resolver rutas relativas.
PROJECT_ROOT = Path(__file__).resolve().parents[1]

# Markdown principal de la memoria.
MARKDOWN_PATH = PROJECT_ROOT / "report" / "memoria.md"

# HTML intermedio usado para exportar a PDF.
HTML_PATH = PROJECT_ROOT / "report" / "memoria.html"


def render_inline(text):
    """Convierte marcas inline simples a HTML."""
    escaped = html.escape(text)
    escaped = re.sub(r"`([^`]+)`", r"<code>\1</code>", escaped)
    escaped = re.sub(r"\*\*([^*]+)\*\*", r"<strong>\1</strong>", escaped)
    return escaped


def render_table(lines):
    """Convierte una tabla Markdown sencilla a HTML."""
    rows = []

    for line in lines:
        cells = [cell.strip() for cell in line.strip().strip("|").split("|")]
        rows.append(cells)

    header = rows[0]
    body = rows[2:]
    output = ["<table>", "<thead><tr>"]

    for cell in header:
        output.append(f"<th>{render_inline(cell)}</th>")

    output.append("</tr></thead>")
    output.append("<tbody>")

    for row in body:
        output.append("<tr>")
        for cell in row:
            output.append(f"<td>{render_inline(cell)}</td>")
        output.append("</tr>")

    output.append("</tbody></table>")
    return "\n".join(output)


def render_markdown(markdown):
    """Renderiza el subconjunto de Markdown usado en la memoria."""
    lines = markdown.splitlines()
    output = []
    paragraph = []
    list_items = []
    index = 0

    def flush_paragraph():
        """Escribe el parrafo acumulado si existe."""
        nonlocal paragraph
        if paragraph:
            output.append(f"<p>{render_inline(' '.join(paragraph))}</p>")
            paragraph = []

    def flush_list():
        """Escribe la lista acumulada si existe."""
        nonlocal list_items
        if list_items:
            output.append("<ul>")
            for item in list_items:
                output.append(f"<li>{render_inline(item)}</li>")
            output.append("</ul>")
            list_items = []

    while index < len(lines):
        line = lines[index]
        stripped = line.strip()

        if not stripped:
            flush_paragraph()
            flush_list()
            index += 1
            continue

        if stripped.startswith("```"):
            flush_paragraph()
            flush_list()
            language = stripped[3:].strip()
            code_lines = []
            index += 1
            while index < len(lines) and not lines[index].strip().startswith("```"):
                code_lines.append(lines[index])
                index += 1
            output.append(f'<pre><code class="language-{html.escape(language)}">{html.escape(chr(10).join(code_lines))}</code></pre>')
            index += 1
            continue

        if stripped.startswith("|") and index + 1 < len(lines) and lines[index + 1].strip().startswith("|---"):
            flush_paragraph()
            flush_list()
            table_lines = [line, lines[index + 1]]
            index += 2
            while index < len(lines) and lines[index].strip().startswith("|"):
                table_lines.append(lines[index])
                index += 1
            output.append(render_table(table_lines))
            continue

        image_match = re.match(r"!\[([^\]]*)\]\(([^)]+)\)", stripped)
        if image_match:
            flush_paragraph()
            flush_list()
            alt_text = html.escape(image_match.group(1))
            source = html.escape(image_match.group(2))
            output.append(f'<figure><img src="{source}" alt="{alt_text}"><figcaption>{alt_text}</figcaption></figure>')
            index += 1
            continue

        heading_match = re.match(r"^(#{1,4})\s+(.*)$", stripped)
        if heading_match:
            flush_paragraph()
            flush_list()
            level = len(heading_match.group(1))
            title = render_inline(heading_match.group(2))
            output.append(f"<h{level}>{title}</h{level}>")
            index += 1
            continue

        if stripped.startswith("- "):
            flush_paragraph()
            list_items.append(stripped[2:])
            index += 1
            continue

        paragraph.append(stripped)
        index += 1

    flush_paragraph()
    flush_list()
    return "\n".join(output)


def build_html(body):
    """Construye el documento HTML completo con estilos de impresión."""
    return f"""<!doctype html>
<html lang="es">
<head>
  <meta charset="utf-8">
  <title>Memoria - Práctica 3 SARSA vs Q-Learning</title>
  <style>
    @page {{
      size: A4;
      margin: 20mm 16mm 18mm 16mm;
    }}
    body {{
      font-family: Arial, Helvetica, sans-serif;
      color: #111827;
      line-height: 1.45;
      font-size: 10.5pt;
    }}
    .print-header {{
      position: fixed;
      top: -11mm;
      right: 0;
      width: 100%;
      text-align: right;
      font-size: 8.5pt;
      color: #374151;
    }}
    h1 {{
      font-size: 24pt;
      margin: 0 0 14px;
    }}
    h2 {{
      font-size: 17pt;
      margin: 34px 0 10px;
      border-bottom: 1px solid #d1d5db;
      padding-bottom: 4px;
      break-after: avoid;
      page-break-after: avoid;
    }}
    h3 {{
      font-size: 13.5pt;
      margin: 20px 0 8px;
    }}
    h4 {{
      font-size: 11.5pt;
      margin: 14px 0 6px;
    }}
    p {{
      margin: 0 0 9px;
    }}
    ul {{
      margin: 4px 0 12px 22px;
      padding: 0;
    }}
    li {{
      margin-bottom: 4px;
    }}
    table {{
      border-collapse: collapse;
      width: 100%;
      margin: 12px 0 16px;
      font-size: 8.7pt;
      break-inside: auto;
      page-break-inside: auto;
    }}
    th, td {{
      border: 1px solid #cbd5e1;
      padding: 5px 6px;
      vertical-align: top;
    }}
    th {{
      background: #f3f4f6;
      font-weight: 700;
    }}
    code {{
      font-family: Consolas, "Courier New", monospace;
      font-size: 9.3pt;
    }}
    pre {{
      background: #f8fafc;
      border: 1px solid #cbd5e1;
      padding: 10px;
      overflow: hidden;
      page-break-inside: avoid;
      white-space: pre;
      font-size: 8.7pt;
    }}
    figure {{
      margin: 14px 0 18px;
      page-break-inside: avoid;
    }}
    figure img {{
      width: 100%;
      max-height: 190mm;
      object-fit: contain;
    }}
    figcaption {{
      color: #4b5563;
      font-size: 8.8pt;
      text-align: center;
      margin-top: 4px;
    }}
  </style>
</head>
<body>
{body}
</body>
</html>
"""


def main():
    """Genera el HTML de la memoria."""
    markdown = MARKDOWN_PATH.read_text(encoding="utf-8")
    body = render_markdown(markdown)
    HTML_PATH.write_text(build_html(body), encoding="utf-8")
    print(HTML_PATH)


if __name__ == "__main__":
    main()

import html
import re
import zipfile
from pathlib import Path
from xml.sax.saxutils import escape


# Raíz del proyecto para resolver rutas de entrada y salida.
PROJECT_ROOT = Path(__file__).resolve().parents[1]

# Markdown editable de la memoria.
MARKDOWN_PATH = PROJECT_ROOT / "report" / "memoria.md"

# DOCX final de la memoria.
DOCX_PATH = PROJECT_ROOT / "report" / "memoria.docx"

# Ancho de pagina util aproximado en EMU para imagenes.
IMAGE_CX = 5_950_000

# Alto de imagen usado para las graficas.
IMAGE_CY = 3_700_000


def xml_text(text):
    """Escapa texto para insertarlo en XML."""
    return escape(text, {"'": "&apos;", '"': "&quot;"})


def run(text, bold=False, italic=False):
    """Crea un run de Word con texto normal o destacado."""
    properties = []
    if bold:
        properties.append("<w:b/>")
    if italic:
        properties.append("<w:i/>")

    props = f"<w:rPr>{''.join(properties)}</w:rPr>" if properties else ""
    return f'<w:r>{props}<w:t xml:space="preserve">{xml_text(text)}</w:t></w:r>'


def inline_runs(text):
    """Convierte marcas inline sencillas de Markdown a runs de Word."""
    parts = []
    cursor = 0
    pattern = re.compile(r"(`[^`]+`|\*\*[^*]+\*\*)")

    for match in pattern.finditer(text):
        if match.start() > cursor:
            parts.append(run(text[cursor:match.start()]))

        token = match.group(0)
        if token.startswith("`"):
            parts.append(run(token[1:-1]))
        elif token.startswith("**"):
            parts.append(run(token[2:-2], bold=True))

        cursor = match.end()

    if cursor < len(text):
        parts.append(run(text[cursor:]))

    return "".join(parts)


def paragraph(text="", style=None, align=None):
    """Crea un parrafo de Word."""
    paragraph_properties = []

    if style:
        paragraph_properties.append(f'<w:pStyle w:val="{style}"/>')

    if align:
        paragraph_properties.append(f'<w:jc w:val="{align}"/>')

    props = f"<w:pPr>{''.join(paragraph_properties)}</w:pPr>" if paragraph_properties else ""
    return f"<w:p>{props}{inline_runs(text)}</w:p>"


def code_paragraph(text):
    """Crea un parrafo monoespaciado para bloques de codigo."""
    return (
        '<w:p><w:pPr><w:pStyle w:val="CodeBlock"/></w:pPr>'
        f'<w:r><w:rPr><w:rFonts w:ascii="Consolas" w:hAnsi="Consolas"/><w:sz w:val="18"/></w:rPr>'
        f'<w:t xml:space="preserve">{xml_text(text)}</w:t></w:r></w:p>'
    )


def table(rows):
    """Crea una tabla de Word desde filas ya separadas."""
    output = [
        "<w:tbl>",
        '<w:tblPr><w:tblW w:w="0" w:type="auto"/><w:tblBorders>'
        '<w:top w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        '<w:left w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        '<w:bottom w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        '<w:right w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        '<w:insideH w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        '<w:insideV w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        "</w:tblBorders></w:tblPr>",
    ]

    for row_index, row in enumerate(rows):
        output.append("<w:tr>")
        for cell in row:
            shade = '<w:shd w:fill="F3F4F6"/>' if row_index == 0 else ""
            output.append(f"<w:tc><w:tcPr>{shade}</w:tcPr>{paragraph(cell)}</w:tc>")
        output.append("</w:tr>")

    output.append("</w:tbl>")
    return "\n".join(output)


def drawing(rel_id, alt_text):
    """Crea un dibujo inline que referencia una imagen embebida."""
    doc_pr_id = int(rel_id.replace("rId", "")) + 100
    return f"""
<w:p>
  <w:pPr><w:jc w:val="center"/></w:pPr>
  <w:r>
    <w:drawing>
      <wp:inline distT="0" distB="0" distL="0" distR="0">
        <wp:extent cx="{IMAGE_CX}" cy="{IMAGE_CY}"/>
        <wp:effectExtent l="0" t="0" r="0" b="0"/>
        <wp:docPr id="{doc_pr_id}" name="{xml_text(alt_text)}"/>
        <wp:cNvGraphicFramePr/>
        <a:graphic>
          <a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture">
            <pic:pic>
              <pic:nvPicPr>
                <pic:cNvPr id="0" name="{xml_text(alt_text)}"/>
                <pic:cNvPicPr/>
              </pic:nvPicPr>
              <pic:blipFill>
                <a:blip r:embed="{rel_id}"/>
                <a:stretch><a:fillRect/></a:stretch>
              </pic:blipFill>
              <pic:spPr>
                <a:xfrm><a:off x="0" y="0"/><a:ext cx="{IMAGE_CX}" cy="{IMAGE_CY}"/></a:xfrm>
                <a:prstGeom prst="rect"><a:avLst/></a:prstGeom>
              </pic:spPr>
            </pic:pic>
          </a:graphicData>
        </a:graphic>
      </wp:inline>
    </w:drawing>
  </w:r>
</w:p>
"""


def render_markdown(markdown):
    """Convierte el Markdown de la memoria a XML de Word."""
    lines = markdown.splitlines()
    body = []
    image_rels = []
    index = 0

    while index < len(lines):
        stripped = lines[index].strip()

        if not stripped:
            index += 1
            continue

        if stripped.startswith("```"):
            index += 1
            while index < len(lines) and not lines[index].strip().startswith("```"):
                body.append(code_paragraph(lines[index]))
                index += 1
            index += 1
            continue

        if stripped.startswith("|") and index + 1 < len(lines) and lines[index + 1].strip().startswith("|---"):
            table_lines = [lines[index]]
            index += 2
            while index < len(lines) and lines[index].strip().startswith("|"):
                table_lines.append(lines[index])
                index += 1

            rows = [[cell.strip() for cell in line.strip().strip("|").split("|")] for line in table_lines]
            body.append(table(rows))
            continue

        image_match = re.match(r"!\[([^\]]*)\]\(([^)]+)\)", stripped)
        if image_match:
            alt_text = image_match.group(1)
            source = image_match.group(2)
            rel_id = f"rId{len(image_rels) + 3}"
            image_rels.append((rel_id, source))
            body.append(drawing(rel_id, alt_text))
            body.append(paragraph(alt_text, align="center"))
            index += 1
            continue

        heading_match = re.match(r"^(#{1,4})\s+(.*)$", stripped)
        if heading_match:
            level = len(heading_match.group(1))
            body.append(paragraph(heading_match.group(2), style=f"Heading{level}"))
            index += 1
            continue

        if stripped.startswith("- "):
            body.append(paragraph("• " + stripped[2:]))
            index += 1
            continue

        body.append(paragraph(stripped))
        index += 1

    return "\n".join(body), image_rels


def document_xml(body):
    """Construye el XML principal del documento DOCX."""
    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"
            xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"
            xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing"
            xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main"
            xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture">
  <w:body>
    {body}
    <w:sectPr>
      <w:headerReference w:type="default" r:id="rId1"/>
      <w:footerReference w:type="default" r:id="rId2"/>
      <w:pgSz w:w="11906" w:h="16838"/>
      <w:pgMar w:top="1134" w:right="907" w:bottom="1134" w:left="907" w:header="454" w:footer="454" w:gutter="0"/>
    </w:sectPr>
  </w:body>
</w:document>
"""


def styles_xml():
    """Define estilos básicos para títulos y bloques de código."""
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:style w:type="paragraph" w:styleId="Normal"><w:name w:val="Normal"/><w:rPr><w:sz w:val="21"/></w:rPr></w:style>
  <w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:basedOn w:val="Normal"/><w:rPr><w:b/><w:sz w:val="36"/></w:rPr></w:style>
  <w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/><w:basedOn w:val="Normal"/><w:rPr><w:b/><w:sz w:val="30"/></w:rPr></w:style>
  <w:style w:type="paragraph" w:styleId="Heading3"><w:name w:val="heading 3"/><w:basedOn w:val="Normal"/><w:rPr><w:b/><w:sz w:val="25"/></w:rPr></w:style>
  <w:style w:type="paragraph" w:styleId="Heading4"><w:name w:val="heading 4"/><w:basedOn w:val="Normal"/><w:rPr><w:b/><w:sz w:val="22"/></w:rPr></w:style>
  <w:style w:type="paragraph" w:styleId="CodeBlock"><w:name w:val="CodeBlock"/><w:basedOn w:val="Normal"/><w:rPr><w:rFonts w:ascii="Consolas" w:hAnsi="Consolas"/><w:sz w:val="18"/></w:rPr></w:style>
</w:styles>
"""


def header_xml():
    """Crea el encabezado alineado a la derecha."""
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:hdr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:p><w:pPr><w:jc w:val="right"/></w:pPr><w:r><w:t>Memoria - Práctica 3 SARSA vs Q-Learning</w:t></w:r></w:p>
</w:hdr>
"""


def footer_xml():
    """Crea el pie con número de página."""
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:ftr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
  <w:p>
    <w:pPr><w:jc w:val="right"/></w:pPr>
    <w:r><w:fldChar w:fldCharType="begin"/></w:r>
    <w:r><w:instrText xml:space="preserve"> PAGE </w:instrText></w:r>
    <w:r><w:fldChar w:fldCharType="end"/></w:r>
  </w:p>
</w:ftr>
"""


def relationships_xml(image_rels):
    """Construye relaciones del documento, incluyendo imagenes."""
    relationships = [
        '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/header" Target="header1.xml"/>',
        '<Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/>',
    ]

    for rel_id, source in image_rels:
        filename = Path(source).name
        relationships.append(f'<Relationship Id="{rel_id}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/{filename}"/>')

    return f"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  {''.join(relationships)}
</Relationships>
"""


def content_types_xml(image_rels):
    """Declara los tipos de contenido del DOCX."""
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
  <Default Extension="xml" ContentType="application/xml"/>
  <Default Extension="svg" ContentType="image/svg+xml"/>
  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
  <Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>
  <Override PartName="/word/header1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.header+xml"/>
  <Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/>
</Types>
"""


def package_relationships_xml():
    """Crea la relación principal del paquete DOCX."""
    return """<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
</Relationships>
"""


def main():
    """Genera el DOCX de la memoria."""
    markdown = MARKDOWN_PATH.read_text(encoding="utf-8")
    body, image_rels = render_markdown(markdown)

    with zipfile.ZipFile(DOCX_PATH, "w", zipfile.ZIP_DEFLATED) as docx:
        docx.writestr("[Content_Types].xml", content_types_xml(image_rels))
        docx.writestr("_rels/.rels", package_relationships_xml())
        docx.writestr("word/document.xml", document_xml(body))
        docx.writestr("word/styles.xml", styles_xml())
        docx.writestr("word/header1.xml", header_xml())
        docx.writestr("word/footer1.xml", footer_xml())
        docx.writestr("word/_rels/document.xml.rels", relationships_xml(image_rels))

        for _, source in image_rels:
            image_path = PROJECT_ROOT / "report" / source
            docx.write(image_path, f"word/media/{image_path.name}")

    print(DOCX_PATH)


if __name__ == "__main__":
    main()

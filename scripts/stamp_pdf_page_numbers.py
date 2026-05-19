from pathlib import Path

from pypdf import PdfReader, PdfWriter
from pypdf.generic import ArrayObject, DecodedStreamObject, DictionaryObject, NameObject


# Raíz del proyecto para resolver la ruta del PDF.
PROJECT_ROOT = Path(__file__).resolve().parents[1]

# PDF que se va a numerar.
PDF_PATH = PROJECT_ROOT / "report" / "memoria.pdf"


def stamp_page_numbers():
    """Añade el número real de página en la esquina inferior derecha."""
    reader = PdfReader(str(PDF_PATH))
    writer = PdfWriter()

    font = DictionaryObject(
        {
            NameObject("/Type"): NameObject("/Font"),
            NameObject("/Subtype"): NameObject("/Type1"),
            NameObject("/BaseFont"): NameObject("/Helvetica"),
        }
    )
    font_ref = writer._add_object(font)

    for page in reader.pages:
        writer.add_page(page)

    for index, page in enumerate(writer.pages, start=1):
        resources = page.get(NameObject("/Resources"), DictionaryObject())
        fonts = resources.get(NameObject("/Font"), DictionaryObject())
        fonts[NameObject("/Fpg")] = font_ref
        resources[NameObject("/Font")] = fonts
        page[NameObject("/Resources")] = resources

        page_width = float(page.mediabox.width)
        x = page_width - 46
        y = 22
        stream = DecodedStreamObject()
        stream.set_data(f"q BT /Fpg 9 Tf {x:.2f} {y:.2f} Td ({index}) Tj ET Q".encode("ascii"))
        stream_ref = writer._add_object(stream)

        contents = page.get(NameObject("/Contents"))
        if contents is None:
            page[NameObject("/Contents")] = stream_ref
        elif isinstance(contents, ArrayObject):
            contents.append(stream_ref)
        else:
            page[NameObject("/Contents")] = ArrayObject([contents, stream_ref])

    with PDF_PATH.open("wb") as pdf_file:
        writer.write(pdf_file)


if __name__ == "__main__":
    stamp_page_numbers()

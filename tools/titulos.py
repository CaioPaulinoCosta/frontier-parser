"""Gera src/App/Assets/Titulos.txt: os títulos da interface como desenho vetorial.

A fonte dos títulos (Chinese Rocks) é comercial e não pode ser distribuída com o projeto.
Para mudar um título, edite TITULOS e rode com o seu arquivo da fonte:

    pip install fonttools
    python tools/titulos.py caminho/ChineseRocks-Regular.otf

Um título que não estiver no arquivo aparece com a fonte do sistema.
"""
import sys
from pathlib import Path

from fontTools.misc.transform import Transform
from fontTools.pens.svgPathPen import SVGPathPen
from fontTools.pens.transformPen import TransformPen
from fontTools.ttLib import TTFont

TITULOS = [
    "Chat Log Assistant", "Filtrar chatlog", "Backup automático", "Configurações",
    "Copiar", "Sobre", "Informação", "Atenção", "Erro", "Confirmar",
]
ESPACO = 7  # entre letras, em % do tamanho da fonte

fonte = TTFont(sys.argv[1])
glifos, mapa = fonte.getGlyphSet(), fonte.getBestCmap()
escala = 100 / fonte["head"].unitsPerEm

linhas = []
for titulo in TITULOS:
    x, pena = 0.0, SVGPathPen(glifos, ntos=lambda n: f"{n:.1f}".rstrip("0").rstrip("."))
    for letra in titulo.upper():
        glifo = glifos[mapa[ord(letra)]]
        glifo.draw(TransformPen(pena, Transform(escala, 0, 0, -escala, x, 0)))
        x += glifo.width * escala + ESPACO
    linhas.append(f"{titulo.upper()}|{x - ESPACO:.1f}|{pena.getCommands()}")

destino = Path(__file__).parent.parent / "src/App/Assets/Titulos.txt"
destino.write_text("\n".join(linhas) + "\n", encoding="utf-8", newline="\n")
altura = TTFont(sys.argv[1])["OS/2"]
print(destino, destino.stat().st_size, "bytes; altura das maiúsculas:", getattr(altura, "sCapHeight", None))

"""Item 13 (11/11/2026): rasteriza digo_icone.svg (Edge headless, fundo transparente) e gera os PNGs + a comparação.

Uso: python gerar_icone.py [--instalar]
  saída: item13/digo_icone_1024.png, _256.png, _128.png, comparacao.png
  --instalar: copia o 128 para Resources/IconesMapaCor/digo__pessoa.png (o ícone do Digo no mapa)
"""
import os, sys, subprocess, tempfile, shutil
from PIL import Image, ImageDraw, ImageFont

AQUI = os.path.dirname(os.path.abspath(__file__))
SVG = os.path.join(AQUI, "digo_icone.svg")
REF = r"C:\Users\Usuário\Pictures\Screenshots\Captura de tela 2026-11-11 151729.png"
EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
DESTINO = os.path.normpath(os.path.join(AQUI, "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse",
                                        "Resources", "IconesMapaCor", "digo__pessoa.png"))


def rasterizar(tam=1024):
    svg = open(SVG, encoding="utf8").read().replace('width="256" height="256"', f'width="{tam}" height="{tam}"', 1)
    tmp = tempfile.mkdtemp(prefix="i13_")
    html = os.path.join(tmp, "i.html")
    open(html, "w", encoding="utf8").write(
        "<!doctype html><html><head><style>html,body{margin:0;padding:0;background:transparent}svg{display:block}</style>"
        f"</head><body>{svg}</body></html>")
    out = os.path.join(tmp, "o.png")
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={tmp}\\perfil",
                    "--default-background-color=00000000", f"--window-size={tam},{tam}", f"--screenshot={out}",
                    "file:///" + html.replace("\\", "/")], check=False, capture_output=True, timeout=60)
    im = Image.open(out).convert("RGBA").crop((0, 0, tam, tam))
    shutil.rmtree(tmp, ignore_errors=True)
    return im


def main():
    big = rasterizar(1024)
    big.save(os.path.join(AQUI, "digo_icone_1024.png"))
    ic = {n: big.resize((n, n), Image.LANCZOS) for n in (256, 128, 48, 32, 24, 17)}
    ic[256].save(os.path.join(AQUI, "digo_icone_256.png"))
    ic[128].save(os.path.join(AQUI, "digo_icone_128.png"))

    # comparação: referência | ícone 256 | 48/32/24/17 (tamanho real e ampliado 4x sem suavizar), em fundo claro e escuro
    ref = Image.open(REF).convert("RGBA"); ref = ref.resize((int(ref.width * 300 / ref.height), 300), Image.LANCZOS)
    W, H = ref.width + 300 + 560, 680
    m = Image.new("RGBA", (W, H), (245, 245, 240, 255))
    d = ImageDraw.Draw(m)
    try: f = ImageFont.truetype("arial.ttf", 16)
    except Exception: f = ImageFont.load_default()
    m.alpha_composite(ref, (10, 30)); d.text((10, 6), "referência", fill=(20, 20, 20), font=f)
    x0 = ref.width + 30
    m.alpha_composite(ic[256], (x0, 52)); d.text((x0, 6), "ícone 256 px", fill=(20, 20, 20), font=f)
    # faixa escura (mapa) embaixo
    d.rectangle((0, 340, W, H), fill=(58, 66, 58, 255))
    d.text((10, 346), "fundo do mapa (escuro) — tamanho real e ampliado 4x (sem suavizar)", fill=(240, 240, 240), font=f)
    d.text((x0 + 290, 6), "tamanho real e 4x (fundo claro)", fill=(20, 20, 20), font=f)
    x = 10
    for n in (48, 32, 24, 17):
        m.alpha_composite(ic[n], (x, 380)); m.alpha_composite(ic[n].resize((n * 4, n * 4), Image.NEAREST), (x, 380 + n + 10))
        d.text((x, 380 + n * 5 + 16), f"{n} px", fill=(240, 240, 240), font=f)
        x += n * 4 + 30
    x = x0 + 290
    for n in (48, 32, 24):
        m.alpha_composite(ic[n], (x, 40)); m.alpha_composite(ic[n].resize((n * 4, n * 4), Image.NEAREST), (x, 40 + n + 8))
        d.text((x, 40 + n * 5 + 12), f"{n} px", fill=(20, 20, 20), font=f)
        x += n * 4 + 20
    m.save(os.path.join(AQUI, "comparacao.png"))
    print("ok", os.path.join(AQUI, "comparacao.png"))
    if "--instalar" in sys.argv:
        ic[128].save(DESTINO); print("instalado", DESTINO)


if __name__ == "__main__":
    main()

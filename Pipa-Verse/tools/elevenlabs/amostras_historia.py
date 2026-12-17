# [19/10/2026] Amostras de voz para o modo história (Prólogo ao Cap. 2): narrador da Cutscene 1/Prólogo, Bia, Bruninho, Marreco
# e a molecada da Pracinha. Conta grátis = só vozes padrão + as vozes criadas por ele (Alice pt-BR). Criança = voz jovem com o tom
# subido como no Unity (AudioSource.pitch: acelera e afina junto) — a amostra já sai com esse tom, para ouvir como fica no jogo.
# Saída: amostras_historia/*.mp3 + Vozes_Historia_Amostras.html (raiz do repositório).
import os, subprocess, html, json
import el, imageio_ffmpeg

AQUI = os.path.dirname(os.path.abspath(__file__))
PASTA = os.path.join(AQUI, "amostras_historia")
RAIZ = os.path.abspath(os.path.join(AQUI, "..", ".."))
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()
os.makedirs(PASTA, exist_ok=True)

VOZES = {"Alice (pt-BR, sua)": "F3QgHxGjUo4vGUYcIzfZ", "George": "JBFqnCBsd6RMkjVDRZzb", "Brian": "nPczCjzI2devNBz1zQrb",
         "Jessica": "cgSgspJ2msm6clMCkdW9", "Laura": "FGY2WhTYpPnrIDTdsKH5", "Sarah": "EXAVITQu4vr4xnSDxMaL",
         "Liam": "TX3LPaxmHKxFdv7VOQHJ", "Will": "bIHbv24MWmeRgasZH58o", "Charlie": "IKne3meq5aSn9XLyUdCD",
         "Harry": "SOYHLrjzK2X1ezoPC6cr", "Callum": "N2lVS1w4EtoT3dr4eOWO"}

PAPEIS = [
    ("narrador", "Narrador (Cutscene 1 e Prólogo)", "Adulto, calmo, lembrando da infância. Fala com \"você\".",
     "Fim de tarde. A cidade inteira com pressa. Lá longe, em cima do morro, alguém ainda solta pipa.", 1.0, "eleven_v4",
     ["Alice (pt-BR, sua)", "George", "Brian"]),
    ("bia", "Bia", "Menina, a que entende de pipa. Firme, mandona, mas gente boa.",
     "Digo! Quem mandou mexer nas minhas varetas? Eu separei pra uma encomenda.", 1.15, "eleven_v4_turbo",
     ["Jessica", "Laura", "Alice (pt-BR, sua)"]),
    ("bruninho", "Bruninho", "Menino provocador, desafia para o amistoso.",
     "Olha o Digo com pipa nova! Quem fez, a Bia? Então bora ver se ela aguenta.", 1.18, "eleven_v4_turbo",
     ["Liam", "Will", "Charlie"]),
    ("marreco", "Marreco", "Menino esperto, conhece todos os caidouros da Vila.",
     "Cheguei primeiro! O mandado é meu! ...Mas tu tirou o cachorro do caminho. Toma, metade é tua.", 1.18, "eleven_v4_turbo",
     ["Harry", "Callum", "Liam"]),
    ("molecada", "Molecada da Pracinha", "As crianças que o jogador cumprimenta na Pracinha (1.1).",
     "E aí! Achei que tu tinha sumido, faz tempo que não aparece aqui.", 1.18, "eleven_v4_turbo",
     ["Will", "Charlie", "Laura"]),
]


def com_tom(origem, destino, tom):
    if abs(tom - 1.0) < 1e-3:
        os.replace(origem, destino); return
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-i", origem, "-af", f"asetrate=44100*{tom},aresample=44100",
                    "-b:a", "128k", destino], check=True)
    os.remove(origem)


usado0 = el.creditos()[0]
linhas = []
for pid, nome, desc, texto, tom, modelo, vozes in PAPEIS:
    cartoes = []
    for i, vn in enumerate(vozes, 1):
        arq = f"{pid}_{i}_{vn.split()[0]}.mp3"
        dest = os.path.join(PASTA, arq)
        if not os.path.exists(dest):
            bruto = dest + ".bruto.mp3"
            ok, erro = el.falar(VOZES[vn], texto, modelo, bruto, {"stability": 0.4, "similarity_boost": 0.8, "style": 0.3})
            if not ok: print("ERRO", arq, erro); continue
            com_tom(bruto, dest, tom)
        cartoes.append(f'<div class="op"><div class="nome">Opção {i} · {html.escape(vn)}</div>'
                       f'<audio controls preload="none" src="tools/elevenlabs/amostras_historia/{arq}"></audio></div>')
        print("ok", arq)
    tomtxt = "" if tom == 1.0 else f" · tom no jogo ×{tom:.2f} (já aplicado na amostra)"
    linhas.append(f'<section><h2>{html.escape(nome)}</h2><p class="desc">{html.escape(desc)}{tomtxt}</p>'
                  f'<p class="fala">“{html.escape(texto)}”</p><div class="ops">{"".join(cartoes)}</div></section>')
usado1, limite = el.creditos()
print("créditos usados nas amostras:", usado1 - usado0, "· total", usado1, "/", limite)

pagina = f"""<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Vozes da História</title><style>
:root {{ --papel:#faf6ee; --cartao:#fff; --tinta:#26253a; --mudo:#77748a; --laranja:#e07a12; --linha:#e6e0d4; }}
@media (prefers-color-scheme: dark) {{ :root:not([data-theme="light"]) {{ --papel:#1d1c27; --cartao:#282736; --tinta:#f1eee6; --mudo:#a6a3b5; --linha:#3a3948; --laranja:#f39a3d; }} }}
* {{ box-sizing:border-box; }} body {{ margin:0; background:var(--papel); color:var(--tinta); font:16px/1.5 "Segoe UI",system-ui,sans-serif; }}
main {{ max-width:900px; margin:0 auto; padding:24px 16px 48px; }} h1 {{ margin:0 0 4px; }} .sub {{ color:var(--mudo); margin:0 0 18px; }}
section {{ background:var(--cartao); border:1px solid var(--linha); border-radius:14px; padding:16px 18px; margin:14px 0; }}
h2 {{ margin:0; font-size:21px; }} .desc {{ color:var(--mudo); font-size:14px; margin:2px 0 8px; }} .fala {{ font-size:18px; margin:0 0 10px; }}
.ops {{ display:grid; grid-template-columns:repeat(auto-fit,minmax(250px,1fr)); gap:10px; }}
.op {{ border:1px solid var(--linha); border-radius:10px; padding:10px; }} .nome {{ font-weight:600; color:var(--laranja); margin-bottom:6px; }}
audio {{ width:100%; }}
</style></head><body><main>
<h1>Vozes da história: escolha uma por personagem</h1>
<p class="sub">Prólogo ao Capítulo 2 · ElevenLabs (conta grátis: só vozes padrão + a sua Alice pt-BR) · o Digo continua com a voz dele</p>
{"".join(linhas)}
</main></body></html>"""
open(os.path.join(RAIZ, "Vozes_Historia_Amostras.html"), "w", encoding="utf-8").write(pagina)
print("página:", os.path.join(RAIZ, "Vozes_Historia_Amostras.html"))

"""Monta saida/ouvir.html: cada fala gerada com o texto, a nota da conferência e um player."""
import html, json, os

AQUI = os.path.dirname(os.path.abspath(__file__))
SAIDA = os.path.join(AQUI, "saida")
falas = json.load(open(os.path.join(AQUI, "falas.json"), encoding="utf-8"))["falas"]
rel_path = os.path.join(SAIDA, "_relatorio.json")
rel = json.load(open(rel_path, encoding="utf-8")) if os.path.exists(rel_path) else {}
orig = "../../../PipaVerse-Unity63/Assets/PipaVerse/Resources/VozDigo/"
linhas = []
for nome, txt in [("saudacao_1", "E aí, cagonete! (original)"), ("saudacao_2", "E aí, ô cara de linguiça! (original)")]:
    linhas.append(f'<tr><td>{nome}</td><td>{html.escape(txt)}</td><td></td><td><audio controls src="{orig}{nome}.wav"></audio></td></tr>')
for f in falas:
    r = rel.get(f["id"], {})
    linhas.append(f'<tr><td>{f["id"]}</td><td>{html.escape(f["texto"])}<br><small>ouvido: {html.escape(r.get("ouvido", ""))}</small></td>'
                  f'<td>{r.get("nota", "")}</td><td><audio controls src="{f["id"]}.wav"></audio></td></tr>')
pagina = f"""<!doctype html><meta charset="utf-8"><title>Voz do Digo</title>
<style>body{{font-family:sans-serif;margin:16px;background:#faf6ee;color:#222}}td{{padding:6px;border-bottom:1px solid #ddd;vertical-align:top}}small{{color:#888}}</style>
<h2>Falas do Digo (voz clonada dos áudios originais)</h2><table>{''.join(linhas)}</table>"""
open(os.path.join(SAIDA, "ouvir.html"), "w", encoding="utf-8").write(pagina)
print(os.path.join(SAIDA, "ouvir.html"))

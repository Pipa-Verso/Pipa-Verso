# [19/10/2026] Dá nome aos prédios baixados: "<nº da folha SELECAO_BR>_<nome>.glb". O Chrome salvou com o nome do Sketchfab
# (vários "residential_complex_modern_apartment_building (N)"), então a ligação é pelo tamanho exato que a API informou
# (log do download) ou, nos já reduzidos para 2K, pelo nome. Os .tmp completos de Downloads (header glTF com o tamanho
# certo) entram também. Grava baixados.json (rot, uid, nome, autor, licença, arquivo) para os créditos.
import json, os, re, shutil, struct, sys
D = os.path.dirname(os.path.abspath(__file__))
P = sys.argv[1]; DL = sys.argv[2]; LOG = sys.argv[3]
sel = {x["rot"]: x for x in json.load(open(os.path.join(D, "br_selecao.json"), encoding="utf8"))}
tam = {int(s.split()[2]): s.split()[0] for s in open(LOG, encoding="utf-8-sig").read().strip().split(";")}
PELO_NOME = {"free__atlanta_corperate_office_building.glb": "0", "old_residential_building_4k.glb": "3", "urban_building.glb": "23",
             "high_rise_office_building.glb": "72", "residental_tower_office__apartment_building.glb": "74",
             "predio_para_sketchfab.glb": "137"}
def glb_ok(p):
    with open(p, "rb") as f: h = f.read(12)
    return h[:4] == b"glTF" and struct.unpack("<I", h[8:12])[0] == os.path.getsize(p)
achados = {}
for n in os.listdir(DL):
    p = os.path.join(DL, n)
    if n.endswith(".tmp") and os.path.getsize(p) in tam and glb_ok(p):
        achados[tam[os.path.getsize(p)]] = p
for n in os.listdir(P):
    p = os.path.join(P, n)
    if not n.endswith(".glb") or re.match(r"^(B?\d+)_", n) and n.split("_")[0] in sel: continue
    if n in PELO_NOME: achados[PELO_NOME[n]] = p
    elif os.path.getsize(p) in tam and glb_ok(p): achados[tam[os.path.getsize(p)]] = p
def slug(s): return re.sub(r"_+", "_", re.sub(r"[^a-z0-9]+", "_", s.lower())).strip("_")[:40]
out = []
for rot, x in sel.items():
    novo = os.path.join(P, f"{rot}_{slug(x['nome'])}.glb")
    if rot in achados and achados[rot] != novo:
        shutil.move(achados[rot], novo)
    out.append({"rot": rot, "uid": x["uid"], "nome": x["nome"], "autor": x["autor"], "lic": x["lic"],
                "arquivo": os.path.basename(novo) if os.path.exists(novo) else None})
json.dump(out, open(os.path.join(D, "baixados.json"), "w", encoding="utf8"), ensure_ascii=False, indent=1)
falta = [o["rot"] for o in out if not o["arquivo"]]
print(len(out) - len(falta), "prontos; faltam:", falta)
print("sobrou na pasta:", [n for n in os.listdir(P) if n.endswith(".glb") and not re.match(r"^B?\d+_", n)])

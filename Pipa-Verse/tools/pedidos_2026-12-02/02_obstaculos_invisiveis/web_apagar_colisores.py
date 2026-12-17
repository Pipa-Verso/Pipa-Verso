# Item 02 (lote 02/12): APAGA do núcleo da cópia de build (PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity) os "_colisor"
# ligados cuja origem na fonte está DESLIGADA ou não existe mais (paredes/rampas invisíveis da b20). Fica: Marquise_elev.001_colisor
# (vem de prefab das torres, lei das torres). Edição de texto do YAML (cópia fechada, ninguém abre o projeto Web): sai o bloco do
# GameObject, os blocos dos componentes dele e a linha "- {fileID: <transform>}" do m_Children do pai. Só apaga folha (sem filhos).
# Uso: python web_apagar_colisores.py simular|aplicar
import sys, re, collections, importlib, numpy as np, shutil, os
sys.path.insert(0, "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/10_colisao_fantasma/scripts")
import base
A = os.path.dirname(os.path.abspath(__file__))
CENA = "D:/Pipa Verse/PipaVerse-Web/Assets/PipaVerse/Cenas/ReeloCity.unity"
modo = sys.argv[1]
base.carregar(os.path.join(A, "dados/fonte_agora.pkl")); from base import *
fonte = collections.defaultdict(list)
for gid, g in GO.items():
    t = GO2TR.get(gid)
    if t: fonte[g["nome"]].append((np.array(mundo(t)[0]), ativo_hier(t)))
importlib.reload(base); base.carregar(os.path.join(A, "dados/nucleo_web.pkl")); from base import *
alvo = {}
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if not tid or c["en"] == "0" or c["trig"] == "1": continue
    n = GO[gid]["nome"]
    if not n.endswith("_colisor") or not ativo_hier(tid) or n.startswith("Marquise_elev"): continue
    p = np.array(mundo(tid)[0]); cand = [f for f in fonte.get(n[:-8], []) if np.linalg.norm(f[0] - p) < 0.06]
    if cand and any(f[1] for f in cand): continue
    filhos = [k for k, t in TR.items() if t["pai"] == tid]
    if filhos: print("RECUSA (tem filhos):", n); continue
    alvo[gid] = (n, tid, TR[tid]["pai"], "origem desligada" if cand else "origem não existe mais")
print("alvos:", len(alvo), collections.Counter(v[3] for v in alvo.values()))
with open(os.path.join(A, "web_apagados.tsv"), "w", encoding="utf-8") as h:
    for gid, (n, tid, pai, m) in sorted(alvo.items(), key=lambda a: a[1][0]): h.write(f"{gid}\t{n}\t{m}\n")
if modo != "aplicar": print("SIMULAR: nada gravado"); sys.exit(0)
apagar = set(); filhos_tirar = collections.defaultdict(set)
for gid, (n, tid, pai, m) in alvo.items():
    apagar.add(gid); apagar.update(GO[gid]["comps"]); filhos_tirar[pai].add(tid)
copia = os.path.join(A, "antes", "PipaVerse-Web_ReeloCity.unity")
if not os.path.exists(copia): shutil.copy2(CENA, copia)
hdr = re.compile(r"^--- !u!(\d+) &(-?\d+)")
out = []; cur = None; buf = []; tirados = 0; linhas_filho = 0
def flush():
    global tirados, linhas_filho
    if cur is None: out.extend(buf); return
    if cur in apagar: tirados += 1; return
    if cur in filhos_tirar:
        alvo_l = {"  - {fileID: %s}\n" % t for t in filhos_tirar[cur]}
        novo = [l for l in buf if l not in alvo_l]; linhas_filho += len(buf) - len(novo); out.extend(novo)
    else: out.extend(buf)
with open(CENA, encoding="utf-8", newline="") as f:
    for line in f:
        m = hdr.match(line)
        if m: flush(); cur = m.group(2); buf = [line]
        else: buf.append(line)
flush()
open(CENA, "w", encoding="utf-8", newline="").writelines(out)
print(f"APLICADO: {tirados} blocos apagados ({len(alvo)} objetos), {linhas_filho} linhas m_Children tiradas")

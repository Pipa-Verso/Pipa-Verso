# t17 rodada17 — FORA DO UNITY: as 47 escadas do escadas_novas.json × as MALHAS que se veem das escadas na ReeloCity (Bairro_Vila em
# (0,0,0); Vila_Mapa_EscadasLaje/Ferro/Blender, malhas com pivô no 0 → caixa m_LocalAABB = caixa no mundo; Cenario/ReeloCity/Malhas/
# Vila_Mapa_Escadas*.asset, YAML). Lance "COM MALHA" se a caixa de alguma malha cobre o centro do lance no plano (±0,5 m) e a altura do lance.
import re, json, glob, os, io, sys, math
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse"
ESC = json.load(open(A + "/Resources/escadas_novas.json", encoding="utf-8"))["escadas"]
V3 = re.compile(r"\{x: ([-\de.]+), y: ([-\de.]+), z: ([-\de.]+)")
caixas = []
for f in sorted(glob.glob(A + "/Cenario/ReeloCity/Malhas/*scad*.asset")):
    t = open(f, encoding="utf-8", errors="ignore").read()
    for corpo in re.split(r"^--- !u!43 &", t, flags=re.M)[1:]:
        n = re.search(r"m_Name: (.*)", corpo); a = re.search(r"m_LocalAABB:\s*\n\s*m_Center: (\{[^}]*\})\s*\n\s*m_Extent: (\{[^}]*\})", corpo)
        if n and a:
            c = [float(x) for x in V3.search(a.group(1)).groups()]; e = [float(x) for x in V3.search(a.group(2)).groups()]
            caixas.append((os.path.basename(f)[:-6] + ":" + n.group(1).strip(), c, e))
print(len(caixas), "malhas de escada")
# Unity importa do Blender com x espelhado? a caixa é do espaço local da malha = mundo (pivô 0, pai em 0)
saida = []; sem = []
for e in ESC:
    sm = (e["sIni"] + e["sFim"]) * 0.5; cx, cz = e["ox"] + e["dx"] * sm, e["oz"] + e["dz"] * sm; topo = e["baseY"] + e["espelho"] * e["degraus"]
    hits = []
    for nome, c, x in caixas:
        if abs(cx - c[0]) <= x[0] + 0.5 and abs(cz - c[2]) <= x[2] + 0.5 and c[1] - x[1] <= topo + 0.3 and c[1] + x[1] >= e["baseY"] - 0.3: hits.append(nome)
    if not hits: sem.append(e["id"])
    saida.append(f"lance {e['id']} centro ({cx:.1f}, {e['baseY']:.2f}…{topo:.2f}, {cz:.1f}): {'COM MALHA — ' + ', '.join(hits[:4]) if hits else 'SEM MALHA de escada que se vê'}")
saida.append(f"\nSEM MALHA DE ESCADA (órfãs): {len(sem)} de {len(ESC)}: {sem}")
open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "escadas_malha.txt"), "w", encoding="utf-8").write("\n".join(saida) + "\n")
print("\n".join(saida[-2:]))

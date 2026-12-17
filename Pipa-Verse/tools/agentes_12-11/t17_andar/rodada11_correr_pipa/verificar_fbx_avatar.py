# t17 rodada11 (15/11/2026) — SÓ LEITURA, sem Unity. Para cada FBX que vira .anim Humanoid com o avatar do PRÓPRIO FBX
# (ImportarClipesGenies / perseg_anim_morador_importar / t17_andar_importar: avatarSetup CreateFromThisModel, mapa e esqueleto vazios no
# .meta → o Unity monta a "T-pose" do avatar com a pose padrão dos ossos gravada no FBX), compara essa pose padrão com a T-pose do
# AVATAR REAL do jogo (EsqueletoAvatar_Humanoide.asset: jogador E moradores — MontadorAvatar.Montar, Catalogo.esqueleto).
# Se a pose padrão do FBX ≠ T-pose real nos ossos do corpo, a conversão osso→músculo (avatar do FBX) e músculo→osso (avatar real) não
# se desfazem → membro girado no jogo (o defeito do andar_jogador da rodada 9: o Unity mediu 13–24° nas pernas).
# Conversão FBX → Unity (validada: o FBX da rodada 7 em pose de repouso bate com a T-pose real a < 0,1°): q = Rz·Ry·Rx (Euler XYZ,
# PreRotation antes), depois (x, −y, −z, w).
# Uso (de tools/): python -I agentes_12-11/t17_andar/rodada11_correr_pipa/verificar_fbx_avatar.py  → imprime e grava verificar_fbx_avatar.txt
import os, sys, re, json, math, shutil, subprocess, tempfile, io
sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
U = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
G = U + "Animacoes/Genies/"
REAL = U + "AvatarProprio/EsqueletoAvatar_Humanoide.asset"
B2J = r"C:/Program Files/Blender Foundation/Blender 5.2/5.2/scripts/addons_core/io_scene_fbx/fbx2json.py"
AQUI = os.path.dirname(os.path.abspath(__file__))
EXTRA = sys.argv[1:]   # FBX avulsos para conferir (ex.: o de repouso da rodada 7)
# (fbx, .anim de destino, quem importa) — ImportarClipesGenies.Fontes + pegar_chao (PrepararAnimacoesGenies) + andar_jogador (t17)
FONTES = [
    ("genies_travessia_045.fbx", "travessia_045", "ImportarClipesGenies"), ("genies_travessia_085.fbx", "travessia_085", "ImportarClipesGenies"),
    ("genies_travessia_135.fbx", "travessia_135", "ImportarClipesGenies"), ("genies_travessia_200.fbx", "travessia_200", "ImportarClipesGenies"),
    ("genies_cadeira_sentar.fbx", "cadeira_sentar", "ImportarClipesGenies"), ("genies_cadeira_sentado.fbx", "cadeira_sentado", "ImportarClipesGenies"),
    ("genies_cadeira_levantar.fbx", "cadeira_levantar", "ImportarClipesGenies"), ("genies_cmu_subir_escada.fbx", "subir_escada", "ImportarClipesGenies"),
    ("genies_cmu_descer_escada.fbx", "descer_escada", "ImportarClipesGenies"), ("genies_andar_natural.fbx", "andar", "ImportarClipesGenies"),
    ("genies_pular_correndo.fbx", "pular_correndo", "ImportarClipesGenies"), ("genies_reacao_cambalear.fbx", "reacao_cambalear", "ImportarClipesGenies"),
    ("genies_reacao_cair.fbx", "reacao_cair", "ImportarClipesGenies"), ("genies_reacao_levantar.fbx", "reacao_levantar", "ImportarClipesGenies"),
    ("genies_recolher_pipa.fbx", "recolher", "ImportarClipesGenies"), ("genies_boiar.fbx", "boiar", "ImportarClipesGenies"),
    ("genies_nadar.fbx", "nadar", "ImportarClipesGenies"),
    ("genies_morador_correr_pipa.fbx", "morador_correr_pipa", "ImportarClipesGenies + perseg_anim_morador_importar.cs"),
    ("genies_pegar_chao_genies.fbx", "pegar_chao", "PrepararAnimacoesGenies"),
    ("genies_andar_jogador.fbx", "andar_jogador", "t17_andar_importar.cs (rodada 9 já regerou no avatar real)"),
    ("genies_cmu_andar.fbx", "(nenhum .anim)", "-"),
]
CORPO = ["Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "LeftUpperLeg", "RightUpperLeg", "LeftLowerLeg", "RightLowerLeg", "LeftFoot",
         "RightFoot", "LeftToes", "RightToes", "LeftShoulder", "RightShoulder", "LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm",
         "LeftHand", "RightHand"]
PERNAS = CORPO[6:14]
LIM = 2.0   # graus: acima disto num osso do corpo a conversão já desloca o membro de forma visível

V = r"\{x: ([-\de.]+), y: ([-\de.]+), z: ([-\de.]+)(?:, w: ([-\de.]+))?\}"
def vec(s): m = re.search(V, s); return tuple(float(g) for g in m.groups() if g is not None)
def ler_avatar(p):
    L = open(p, encoding="utf-8").read().split("\n")
    i0 = next(i for i, l in enumerate(L) if l.startswith("  m_HumanDescription:"))
    mapa, esq = {}, {}
    for i in range(i0, len(L)):
        l = L[i]
        if l.startswith("    - m_BoneName:"): mapa[L[i + 1].split(":", 1)[1].strip()] = l.split(":", 1)[1].strip()
        if l.startswith("    - m_Name:"): esq[l.split(":", 1)[1].strip()] = (vec(L[i + 2]), vec(L[i + 3]))
    return mapa, esq

def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw * bx + ax * bw + ay * bz - az * by, aw * by - ax * bz + ay * bw + az * bx, aw * bz + ax * by - ay * bx + az * bw, aw * bw - ax * bx - ay * by - az * bz)
def qeixo(e, g):
    h = math.radians(g) / 2; s = math.sin(h); return (s if e == 0 else 0.0, s if e == 1 else 0.0, s if e == 2 else 0.0, math.cos(h))
def qeuler(r):   # FBX eEulerXYZ: X primeiro → R = Rz·Ry·Rx
    return qmul(qeixo(2, r[2]), qmul(qeixo(1, r[1]), qeixo(0, r[0])))
def ang(a, b): d = abs(sum(x * y for x, y in zip(a, b))); return math.degrees(2 * math.acos(min(1.0, d)))

def ler_fbx(fbx):
    tmp = tempfile.mkdtemp(prefix="t17r11_"); c = os.path.join(tmp, os.path.basename(fbx)); shutil.copy(fbx, c)
    subprocess.run([sys.executable, "-I", B2J, c], capture_output=True)
    d = json.load(open(os.path.splitext(c)[0] + ".json", encoding="utf-8")); shutil.rmtree(tmp, ignore_errors=True)
    obj = next(x for x in d if x[0] == "Objects")[3]
    ossos, malhas, poses = {}, 0, 0
    for n in obj:
        if n[0] == "Geometry": malhas += 1
        if n[0] == "Pose": poses += 1
        if n[0] != "Model": continue
        nome = str(n[1][1]).split("\x00")[0].split("::")[0]
        props = {}
        for ch in n[3]:
            if ch[0] == "Properties70":
                for p in ch[3]:
                    if p[0] == "P": props[p[1][0]] = p[1][4:]
        rot = [float(v) for v in props.get("Lcl Rotation", [0, 0, 0])]; pre = [float(v) for v in props.get("PreRotation", [0, 0, 0])]
        ordem = int(props["RotationOrder"][0]) if props.get("RotationOrder") else 0
        q = qmul(qeuler(pre), qeuler(rot))
        ossos[nome] = {"q": (q[0], -q[1], -q[2], q[3]), "ordem": ordem}
    return ossos, malhas, poses

mapa, esq = ler_avatar(REAL)
SAI = []
def log(s=""): print(s); SAI.append(s)
log("t17 rodada11 — pose padrão do FBX (= T-pose do avatar que o Unity monta do próprio FBX) × T-pose do AVATAR REAL")
log("avatar real: " + REAL + " (jogador e moradores: MontadorAvatar.Montar → Catalogo.esqueleto = EsqueletoAvatar.prefab)")
log("limite: %.1f° por osso do corpo (pernas, tronco, braços)\n" % LIM)
res = []
for fbx, anim, quem in FONTES + [(e, "(avulso)", "argumento") for e in EXTRA]:
    p = fbx if os.path.isabs(fbx) else G + fbx
    if not os.path.exists(p): log("%-32s SEM ARQUIVO" % fbx); continue
    ossos, nm, npz = ler_fbx(p)
    difs = {}
    for h in CORPO:
        b = mapa.get(h)
        if b in ossos and b in esq: difs[h] = ang(ossos[b]["q"], esq[b][1])
    perna = max((difs[h] for h in PERNAS if h in difs), default=0); corpo = max(difs.values(), default=0)
    pior = sorted(difs.items(), key=lambda kv: -kv[1])[:4]
    ordens = sorted(set(o["ordem"] for o in ossos.values()))
    defeito = corpo > LIM
    res.append((os.path.basename(fbx), anim, quem, defeito, perna, corpo))
    log("%-32s → %-20s malhas %d, BindPose %d, RotationOrder %s, ossos achados %d/%d | pernas máx %5.1f°, corpo máx %5.1f° | %s | pior: %s" % (
        os.path.basename(fbx), anim, nm, npz, ordens, len(difs), len(CORPO), perna, corpo, "MESMO DEFEITO" if defeito else "ok",
        ", ".join("%s %.1f°" % kv for kv in pior)))
    if "morador_correr_pipa" in fbx or "andar_jogador" in fbx:
        log("      pernas: " + "  ".join("%s %.1f°" % (h, difs.get(h, -1)) for h in PERNAS))
log("")
log("COM O DEFEITO (pose padrão ≠ T-pose real): " + (", ".join("%s (%s; %s)" % (a, f, q) for f, a, q, d, _, _ in res if d) or "nenhum"))
log("SEM o defeito: " + (", ".join(a for f, a, q, d, _, _ in res if not d) or "nenhum"))
open(os.path.join(AQUI, "verificar_fbx_avatar.txt"), "w", encoding="utf-8").write("\n".join(SAI) + "\n")

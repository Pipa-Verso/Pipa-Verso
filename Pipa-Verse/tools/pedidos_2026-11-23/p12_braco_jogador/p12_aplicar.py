# P12 (25/11/2026) - aplicar / desfazer a abertura do ombro ESQUERDO na pose de empinar (pose_empinar_lados.json).
# PREPARADO, NAO APLICADO. So roda de verdade com: a trava do Unity na mao do P12, o Unity fechado e --aprovado-eduardo
# (a animacao de empinar do jogador e APROVADA; so muda depois de ele aprovar a nova no Blender).
#
#   python p12_aplicar.py --seco --graus 4        gera novo/pose_empinar_lados.json e confere (NAO toca em Assets)
#   python p12_aplicar.py --aplicar --graus 4 --aprovado-eduardo
#   python p12_aplicar.py --desfazer              devolve a copia de antes/ e confere o md5 original
#
# O que muda: em TODOS os 61 quadros, o braco esquerdo inteiro (LeftArm, LeftForeArm, LeftHand e dedos) gira --graus em
# volta do eixo frente-tras do tronco daquele quadro, com centro no ombro (abducao pura: cotovelo, punho, dedos e torcao
# ficam como estao; a mao acompanha o braco). Nenhum outro osso muda: os numeros deles ficam byte a byte iguais.
# ATENCAO: os NPCs que empinam leem o mesmo arquivo (EmpinarComoJogador). Se a copia _npc do P04 estiver aplicada, so o
# jogador muda; se nao estiver, os NPCs mudam junto - combinar com o P04 antes de aplicar.
import sys, io, os, re, json, hashlib, shutil, datetime
import numpy as np

AQUI = os.path.dirname(os.path.abspath(__file__))
TOOLS = os.path.abspath(os.path.join(AQUI, "..", ".."))
ALVO = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_empinar_lados.json"
MD5_ORIGINAL = "cb344ec73d6295027a537364a2f0d8dc"          # md5 do arquivo aprovado (gravado na fase 1; ver RELATORIO.md)
ANTES = os.path.join(AQUI, "antes"); NOVO = os.path.join(AQUI, "novo")

def md5(f): return hashlib.md5(open(f, "rb").read()).hexdigest()
def quat_de_matriz(M):
    t = np.trace(M)
    if t > 0: s = np.sqrt(t + 1.0) * 2; q = [(M[2, 1] - M[1, 2]) / s, (M[0, 2] - M[2, 0]) / s, (M[1, 0] - M[0, 1]) / s, 0.25 * s]
    elif M[0, 0] > M[1, 1] and M[0, 0] > M[2, 2]: s = np.sqrt(1.0 + M[0, 0] - M[1, 1] - M[2, 2]) * 2; q = [0.25 * s, (M[0, 1] + M[1, 0]) / s, (M[0, 2] + M[2, 0]) / s, (M[2, 1] - M[1, 2]) / s]
    elif M[1, 1] > M[2, 2]: s = np.sqrt(1.0 + M[1, 1] - M[0, 0] - M[2, 2]) * 2; q = [(M[0, 1] + M[1, 0]) / s, 0.25 * s, (M[1, 2] + M[2, 1]) / s, (M[0, 2] - M[2, 0]) / s]
    else: s = np.sqrt(1.0 + M[2, 2] - M[0, 0] - M[1, 1]) * 2; q = [(M[0, 2] + M[2, 0]) / s, (M[1, 2] + M[2, 1]) / s, 0.25 * s, (M[1, 0] - M[0, 1]) / s]
    return np.array(q)

def gerar(origem, destino, graus):
    """Le o json original como TEXTO, troca so os numeros dos ossos do braco esquerdo e grava. Devolve o resumo da conferencia."""
    os.environ["P12_POSE"] = origem
    sys.path.insert(0, AQUI)
    import p12_simular as S
    av = S.Avatar(); txt = io.open(origem, encoding="utf-8").read()
    m = re.search(r'("rot": \[)(.*?)(\])', txt, re.S); tok = m.group(2).split(", "); n = len(av.nomes)
    assert len(tok) == av.nq * n * 4, "formato inesperado do campo rot"
    braco = [i for i, k in enumerate(av.nomes) if k.startswith("Left") and ("Arm" in k or "Hand" in k) and "Shoulder" not in k]
    for f in range(av.nq):
        D, P = av.posar(f, ik=False)
        up = P["Neck"] - P["Hips"]; up /= np.linalg.norm(up); dr = P["RightArm"] - P["LeftArm"]; dr -= up * np.dot(dr, up); dr /= np.linalg.norm(dr)
        fr = np.cross(dr, up); R = S.eixo_ang(fr, graus); v = P["LeftHand"] - P["LeftArm"]
        if np.dot(R @ v - v, -dr) < 0: R = S.eixo_ang(fr, -graus)
        for i in braco:
            q = quat_de_matriz(R @ S.qmat(av.rot[f, i])); q /= np.linalg.norm(q)
            if np.dot(q, av.rot[f, i]) < 0: q = -q                      # mesmo hemisferio do original (o Slerp do jogo nao da a volta)
            for c in range(4): tok[(f * n + i) * 4 + c] = repr(round(float(q[c]), 6))
    novo = txt[:m.start(2)] + ", ".join(tok) + txt[m.end(2):]
    os.makedirs(os.path.dirname(destino), exist_ok=True); io.open(destino, "w", encoding="utf-8", newline="").write(novo)
    # conferencia: so o braco esquerdo mudou; abducao subiu o pedido em todos os quadros
    a, b = json.loads(txt), json.loads(novo); ra = np.array(a["rot"]).reshape(av.nq, n, 4); rb = np.array(b["rot"]).reshape(av.nq, n, 4)
    outros = [i for i in range(n) if i not in braco]
    assert np.array_equal(ra[:, outros], rb[:, outros]) and a["quadril"] == b["quadril"] and a["ossos"] == b["ossos"], "mudou osso que nao devia"
    os.environ["P12_POSE"] = destino
    import importlib; importlib.reload(S); av2 = S.Avatar(); d = []
    for f in range(av.nq):
        a0 = av.abd(av.posar(f, ik=False)[1])[0]; a1 = av2.abd(av2.posar(f, ik=False)[1])[0]; d.append(a1 - a0)
    return "ossos mudados %d de %d (so braco esquerdo); abducao do ombro esq. sobe %.2f..%.2f graus nos %d quadros" % (len(braco), n, min(d), max(d), av.nq)

def trava_do_p12():
    f = os.path.join(TOOLS, ".trava_unity", "dono.txt")
    return os.path.exists(f) and "P12" in io.open(f, encoding="utf-8", errors="replace").read()

if __name__ == "__main__":
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
    graus = float(sys.argv[sys.argv.index("--graus") + 1]) if "--graus" in sys.argv else 4.0
    if "--seco" in sys.argv:
        print("SECO (nada em Assets):", gerar(ALVO, os.path.join(NOVO, "pose_empinar_lados.json"), graus))
        print("original md5", md5(ALVO), "| gerado md5", md5(os.path.join(NOVO, "pose_empinar_lados.json")), "em", NOVO)
    elif "--aplicar" in sys.argv:
        if "--aprovado-eduardo" not in sys.argv: sys.exit("RECUSADO: falta --aprovado-eduardo (a animacao do jogador so muda depois de ele aprovar no Blender)")
        if not trava_do_p12(): sys.exit("RECUSADO: a trava do Unity (tools/.trava_unity/dono.txt) nao esta com o P12")
        if os.path.exists(os.path.join(TOOLS, ".PARAR_MEMORIA")): sys.exit("RECUSADO: PARAR_MEMORIA")
        if md5(ALVO) != MD5_ORIGINAL: sys.exit("RECUSADO: o arquivo no Assets nao e mais o original aprovado (md5 %s); outro agente mexeu - conferir antes" % md5(ALVO))
        os.makedirs(ANTES, exist_ok=True); copia = os.path.join(ANTES, "pose_empinar_lados_%s.json" % datetime.datetime.now().strftime("%Y-%m-%d_%H%M"))
        shutil.copy2(ALVO, copia); assert md5(copia) == MD5_ORIGINAL
        io.open(os.path.join(ANTES, "ULTIMA_COPIA.txt"), "w", encoding="utf-8").write(copia)
        print("copia de antes:", copia, md5(copia)); print("APLICADO:", gerar(copia, ALVO, graus)); print("novo md5", md5(ALVO), "(o .meta nao muda)")
    elif "--desfazer" in sys.argv:
        if not trava_do_p12(): sys.exit("RECUSADO: a trava do Unity nao esta com o P12")
        copia = io.open(os.path.join(ANTES, "ULTIMA_COPIA.txt"), encoding="utf-8").read().strip()
        shutil.copy2(copia, ALVO); ok = md5(ALVO) == MD5_ORIGINAL
        print("DESFEITO:", ALVO, md5(ALVO), "= original" if ok else "DIFERENTE DO ORIGINAL - CONFERIR"); sys.exit(0 if ok else 1)
    else: print(__doc__ or "uso: --seco | --aplicar --aprovado-eduardo | --desfazer  [--graus N]")

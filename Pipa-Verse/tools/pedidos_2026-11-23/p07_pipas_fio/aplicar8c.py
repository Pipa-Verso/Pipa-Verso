# -*- coding: utf-8 -*-
"""P04_PELE_BRACO (25/11): a pose CALCULADA de empinar (Resources/pose_empinar_lados.json, a "pose base de perto") deixa a pele do
braço esquerdo encostando no tronco: margem medida no .obj de 0,0° (Vitor, BASE4) e 1,0° (corpo recmDqo, NAT5) antes de entrar
(pele_limiar_obj.py → medidas/pele_limiar.txt). Abre o braço esquerdo GRAUS (padrão 5°) em volta do eixo frente–trás DO PEITO
(Spine2) em todos os 61 quadros: a rotação global do LeftArm e de todos os filhos (LeftForeArm, LeftHand, dedos) é pré-multiplicada
pela mesma rotação, então o braço inteiro gira no ombro e cotovelo/punho/dedos ficam com os mesmos ângulos relativos (não torce
nada para compensar). O sentido é o que AFASTA o cotovelo do lado esquerdo do peito.
Reversível: --desfazer devolve a cópia de antes/. SÓ com a trava, fora do Play; depois reimportar (p07_reimportar.cs reimporta).
Uso: python aplicar8c.py [--seco] [--desfazer] [--graus=5]"""
import os, sys, json, math, shutil, datetime, glob
F = os.environ.get("POSE_8C", r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/pose_empinar_lados.json")
AQ = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv
GRAUS = next((float(a.split("=")[1]) for a in sys.argv if a.startswith("--graus=")), 5.0)
if DESF:
    cs = sorted(glob.glob(os.path.join(A, os.path.basename(F)[:-5] + "_antes_aplicar8c_*.json")))
    if not cs: print("sem cópia de antes: nada feito"); sys.exit(1)
    if not SECO: shutil.copy2(cs[-1], F)
    print(("[seco] " if SECO else "") + "devolvido de " + os.path.basename(cs[-1])); sys.exit(0)
def qmul(a, b):
    ax, ay, az, aw = a; bx, by, bz, bw = b
    return (aw*bx + ax*bw + ay*bz - az*by, aw*by - ax*bz + ay*bw + az*bx, aw*bz + ax*by - ay*bx + az*bw, aw*bw - ax*bx - ay*by - az*bz)
def qrot(q, v):
    x, y, z, w = q; p = (v[0], v[1], v[2], 0.0); qc = (-x, -y, -z, w); r = qmul(qmul(q, p), qc); return r[:3]
def eixo(ax, ang):
    n = math.sqrt(sum(c * c for c in ax)); s = math.sin(ang / 2) / n; return (ax[0] * s, ax[1] * s, ax[2] * s, math.cos(ang / 2))
txt = open(F, encoding="utf-8").read(); d = json.loads(txt); nb = len(d["ossos"]); Q = d["quadros"]; R = d["rot"]
idx = {n: i for i, n in enumerate(d["ossos"])}
braco = [i for n, i in idx.items() if n in ("LeftArm", "LeftForeArm", "LeftHand") or n.startswith("LeftHand")]
s2 = idx["Spine2"]; la = idx["LeftArm"]
# direção de repouso do braço esquerdo do Genies (A-pose: para fora e um pouco para baixo, x direita = +x → esquerda = −x)
rep = (-0.87, -0.5, 0.0)
mud = 0; antes_abd = []; depois_abd = []
for q in range(Q):
    qs2 = tuple(R[4 * (q * nb + s2):4 * (q * nb + s2) + 4]); fr = qrot(qs2, (0, 0, 1)); esq = qrot(qs2, (-1, 0, 0)); cima = qrot(qs2, (0, 1, 0))
    qla = tuple(R[4 * (q * nb + la):4 * (q * nb + la) + 4]); v = qrot(qla, rep)
    melhor = None
    for sg in (1, -1):
        rq = eixo(fr, sg * math.radians(GRAUS)); v2 = qrot(rq, v)
        if melhor is None or sum(a * b for a, b in zip(v2, esq)) > melhor[0]: melhor = (sum(a * b for a, b in zip(v2, esq)), rq, v2)
    rq = melhor[1]
    ab = lambda u: math.degrees(math.asin(max(-1, min(1, sum(a * b for a, b in zip(u, esq)) / math.sqrt(sum(c * c for c in u))))))
    antes_abd.append(ab(v)); depois_abd.append(ab(melhor[2]))
    for i in braco:
        k = 4 * (q * nb + i); n = qmul(rq, tuple(R[k:k + 4])); R[k:k + 4] = list(n); mud += 1
print(f"{'[seco] ' if SECO else ''}pose_empinar_lados: {Q} quadros × {len(braco)} ossos do braço esq. girados {GRAUS:+.0f}° no ombro "
      f"(eixo frente do peito); abd do úmero (aprox., direção de repouso A-pose) {min(antes_abd):.1f}…{max(antes_abd):.1f}° → {min(depois_abd):.1f}…{max(depois_abd):.1f}°")
if not SECO:
    os.makedirs(A, exist_ok=True); shutil.copy2(F, os.path.join(A, os.path.basename(F)[:-5] + f"_antes_aplicar8c_{C}.json"))
    open(F, "w", encoding="utf-8").write(json.dumps(d, ensure_ascii=False, separators=(", ", ": ")))

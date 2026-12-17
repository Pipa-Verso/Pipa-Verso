"""Item 12 (02/12/2026) — conferência contra regressão: "o skate entra no chão no desnível calçada→grama na manobra".

Lê Skate.cs do disco e REPROVA (código de saída 1) se a proteção sumir:
  1. no ramo Pop/Ar/Pouso do Animar, o voo/pouso chama SobeAcimaDoChao(pb, rb) e sobe corpo (origem) e shape (pb) juntos
     ANTES do board.transform.SetPositionAndRotation(pb, rb);
  2. no Pop e no Pouso com rodas no chão o yChaoOllie acompanha o chão de agora;
  3. SobeAcimaDoChao confere rodas + baixo + lixa do shape contra a máscara do ChaoMundo.
Uso: python tools/pedidos_2026-12-02/12_skate_chao/conferir.py
"""
import os, re, sys

RAIZ = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
SK = os.path.join(RAIZ, "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts", "Skate.cs")
src = open(SK, encoding="utf-8-sig").read()
falhas = []

i0 = src.find("if (anim == Anim.Pop || anim == Anim.Ar || anim == Anim.Pouso)")
i1 = src.find("board.transform.SetPositionAndRotation(pb, rb);", i0)
ramo = src[i0:i1] if i0 >= 0 and i1 > i0 else ""
if not ramo:
    falhas.append("ramo Pop/Ar/Pouso do Animar não encontrado")
else:
    if not re.search(r"SobeAcimaDoChao\(pb,\s*rb\)", ramo):
        falhas.append("voo/pouso não chama SobeAcimaDoChao(pb, rb) antes de pôr o shape")
    if not re.search(r"pb\s*\+=\s*Vector3\.up\s*\*\s*sobeChao", ramo) or not re.search(r"origem\s*\+=\s*Vector3\.up\s*\*\s*sobeChao", ramo):
        falhas.append("corpo (origem) e shape (pb) não sobem juntos")
    if not re.search(r"anim == Anim\.Pouso \|\| anim == Anim\.Pop\) && !noAr\) yChaoOllie = transform\.position\.y - board\.AlturaShape", ramo):
        falhas.append("Pop/Pouso no chão não acompanham o chão de agora (yChaoOllie)")

m = re.search(r"float SobeAcimaDoChao\(Vector3 pb, Quaternion rb\)(.*?)\n        }\n", src, re.S)
if not m:
    falhas.append("método SobeAcimaDoChao sumiu")
else:
    corpo = m.group(1)
    for oque, pad in (("rodas", r"board\.PosRodas"), ("baixo do shape", r"0\.03f \+ ponta"), ("lixa", r"LIXA_PLANA \+ ponta")):
        if not re.search(pad, corpo):
            falhas.append("SobeAcimaDoChao não confere " + oque)
m2 = re.search(r"float AbaixoDoChao\(Vector3 w\)(.*?)\n        }\n", src, re.S)
if not m2 or "ChaoMundo.Mascara" not in m2.group(1):
    falhas.append("AbaixoDoChao não usa a máscara do ChaoMundo")

if falhas:
    print("REPROVADO — item 12 voltou:")
    for f in falhas:
        print("  -", f)
    sys.exit(1)
print("OK — item 12: shape do voo/pouso nunca abaixo do chão real (Skate.cs)")

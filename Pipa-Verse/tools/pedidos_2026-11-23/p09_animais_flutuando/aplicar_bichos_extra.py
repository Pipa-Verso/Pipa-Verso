# -*- coding: utf-8 -*-
"""P09 (25/11) — os dois bichos que faltavam na física única (ChaoMundo/ApoioNoChao):
  - Diarias/GatoMissao.cs (gato da diária da Dona Cida): liga o ApoioNoChao no modelo (como o Gato) e o raio próprio do passo
    (0,5 m acima / 0,7 m abaixo, Tri.MascaraCenario) vira ChaoMundo.Medir. O movimento (NavMesh.CalculatePath + passo próprio) não muda.
  - Perseguicao/CaoAtras.cs (cão que persegue): APAGA o LateUpdate de assentar próprio e os campos dele (ySuave, inclinacao,
    raioDe, chaoNormal, chaoY, temChao, raioQuadro). O ApoioNoChao do cão (posto pelo CaoDeRua) roda depois (ordem 10040) e já
    mandava no visual; o código dele estava morto (LEI: substituído = apagado).
Âncoras únicas; só grava se o md5 da fonte for o conferido em 25/11 13:01 (cópias em antes/*_2026-11-25_1301.cs).
Uso: python -I aplicar_bichos_extra.py [--ensaio] [--copia DIR] [--fonte DIR] | --desfazer   (gravar no Assets exige as travas)
"""
import os, sys, hashlib, json, shutil

RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
REPO = r"D:/Pipa Verse/Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
REG = os.path.join(AQUI, "bichos_extra_aplicado.json")
M = "25/11/2026 (P09, física única)"
MD5_FONTE = {"Diarias/GatoMissao.cs": "ec96977c698be4cb6b5627ec4469f549", "Perseguicao/CaoAtras.cs": "042995e0672740cff8aab0aa57acca26"}
ANTES = {"Diarias/GatoMissao.cs": "antes/GatoMissao_2026-11-25_1301.cs", "Perseguicao/CaoAtras.cs": "antes/CaoAtras_2026-11-25_1301.cs"}

def L(s): return s.replace("\r\n", "\n")
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None

def gato(t):
    a = "            anim = GetComponentInChildren<Animator>();\n            origem = transform.position;\n"
    b = ("            anim = GetComponentInChildren<Animator>();\n"
         "            if (anim != null) gameObject.AddComponent<ApoioNoChao>().Usar(anim.transform, true, 0.45f);   // " + M + "\n"
         "            origem = transform.position;\n")
    c = "            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 1.2f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = hit.point.y;\n"
    d = "            if (ChaoMundo.Medir(p, transform, out var chY, out _, out _, 0.5f)) p.y = chY;   // " + M + " (era raio de 0,5/0,7 m; parte de 0,5 m como antes: não sobe em banco/mesa)\n"
    for x, y in ((a, b), (c, d)):
        if t.count(x) != 1: return None, f"âncora {t.count(x)}x: {x.strip()[:70]!r}"
        t = t.replace(x, y)
    return t, ""

def cao(t):
    campos = "        float ySuave; Quaternion inclinacao = Quaternion.identity; Vector3 raioDe, chaoNormal = Vector3.up; float chaoY; bool temChao; int raioQuadro = -999;\n"
    if t.count(campos) != 1: return None, "campos do assentar não achados 1x"
    i = t.find(campos); ini_coment = t.rfind("\n", 0, t.rfind("        // assentar no chão", 0, i)) + 1 if "        // assentar no chão" in t[max(0, i - 200):i] else i
    t = t[:ini_coment] + "        // " + M + ": o assentar próprio (ySuave/raioDe/…) foi APAGADO — o ApoioNoChao do cão manda no visual\n" + t[i + len(campos):]
    a = "            if (cao != null && cao.enabled) { cao.enabled = false; casa = transform.position; ySuave = transform.position.y; }"
    if t.count(a) != 1: return None, "linha do ySuave no Agir não achada 1x"
    t = t.replace(a, "            if (cao != null && cao.enabled) { cao.enabled = false; casa = transform.position; }")
    ini = "        void LateUpdate()\n        {\n            if (modo == Modo.Nada || visual == null) return;\n            // assenta o visual no chão de verdade"
    if t.count(ini) != 1: return None, "LateUpdate do assentar não achado 1x"
    i = t.find(ini); k = t.find("{", i); nivel = 0; j = k
    for j in range(k, len(t)):
        if t[j] == "{": nivel += 1
        elif t[j] == "}":
            nivel -= 1
            if nivel == 0: break
    fim = t.find("\n", j) + 1
    while t[fim:fim + 1] == "\n": fim += 1
    return t[:i] + t[fim:], ""

def main():
    if "--desfazer" in sys.argv:
        if not os.path.exists(REG): print("nada aplicado"); return 1
        t = os.path.join(REPO, "tools")
        if not (os.path.isdir(os.path.join(t, ".trava_unity")) and os.path.isdir(os.path.join(t, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
        reg = json.load(open(REG, encoding="utf-8"))
        for rel, md5_depois in reg.items():
            if md5(open(os.path.join(RAIZ, rel), "rb").read()) != md5_depois: print("FALHA:", rel, "mudou depois do P09 — desfazer à mão"); return 1
        for rel in reg: shutil.copyfile(os.path.join(AQUI, ANTES[rel]), os.path.join(RAIZ, rel)); print("devolvido", rel)
        os.remove(REG); return 0
    ensaio = "--ensaio" in sys.argv; destino = arg("--copia") or RAIZ; fonte = arg("--fonte") or RAIZ
    if destino == RAIZ and not ensaio:
        t = os.path.join(REPO, "tools")
        if not (os.path.isdir(os.path.join(t, ".trava_unity")) and os.path.isdir(os.path.join(t, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
    saida = {}
    for rel, fn in (("Diarias/GatoMissao.cs", gato), ("Perseguicao/CaoAtras.cs", cao)):
        p = os.path.join(fonte, rel)
        if not os.path.exists(p): p = os.path.join(RAIZ, rel)
        b = open(p, "rb").read(); txt = b.decode("utf-8-sig")
        if M in txt: print("já aplicado:", rel); continue
        if md5(b) != MD5_FONTE[rel]: print(f"FALHA: {rel} mudou desde 25/11 13:01 (md5 {md5(b)}) — conferir à mão"); return 1
        crlf = "\r\n" in txt; novo, erro = fn(L(txt))
        if novo is None: print(f"FALHA {rel}: {erro}"); return 1
        if crlf: novo = novo.replace("\n", "\r\n")
        saida[rel] = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + novo.encode("utf-8")
    print("conferido:", ", ".join(saida) or "(nada a fazer)")
    if ensaio: return 0
    reg = {}
    for rel, dados in saida.items():
        d = os.path.join(destino, rel); os.makedirs(os.path.dirname(d), exist_ok=True); open(d, "wb").write(dados)
        reg[rel] = md5(dados); print("gravado", d)
        nv = os.path.join(AQUI, "novo/Scripts", rel); os.makedirs(os.path.dirname(nv), exist_ok=True); open(nv, "wb").write(dados)
    if destino == RAIZ: json.dump(reg, open(REG, "w", encoding="utf-8"), indent=1)
    return 0

if __name__ == "__main__": sys.exit(main())

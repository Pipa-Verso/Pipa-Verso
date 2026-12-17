# -*- coding: utf-8 -*-
"""P04 DIGO (25/11/2026): o Digo flutua +15…+33 mm em pé (censos V3/V4 dos animais: "pessoa Digo [idle_peso SEM_PES]", pedra a 6,00) porque o
avatar visível dele (DigoNovoVisual: Digo_genies2 copiando a pose do motor pelo EspelhoHumanoide) NÃO tem o PesNoChaoNpc — a sola dele nunca
passa pela física única dos pés (os moradores sim). Correção: na montagem do visual, o MESMO PesNoChaoNpc dos moradores é ligado ao Animator
visível do Digo (Usar), e com ele a SolaDoCalcado e o limite do tornozelo quando esses patches estiverem em vigor. O PesNoChaoNpc roda depois da
cópia de pose (ordem 10050 > EspelhoHumanoide 10000), então ajusta a pose que se vê. Arquivo: Avatar/DigoNovoVisual.cs (= HEAD).
Uso: python -I aplicarDigo.py [--copia DIR | --desfazer]"""
import os, sys, shutil
REPO = r"D:/Pipa Verse/Pipa-Verse"; RAIZ = REPO + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = REPO + "/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10); REL = "Avatar/DigoNovoVisual.cs"
TROCAS = [
 ("            espelho.depoisDeCopiar = PesNaLargura;" + NL,
  "            espelho.depoisDeCopiar = PesNaLargura;" + NL +
  "            // 25/11/2026 (P04 DIGO): o Digo flutuava +15…+33 mm em pé (sem PesNoChaoNpc): a mesma física dos pés dos moradores no visível" + NL +
  "            { var pes = GetComponent<PesNoChaoNpc>(); if (pes == null) pes = gameObject.AddComponent<PesNoChaoNpc>(); pes.Usar(anim); }" + NL),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    travas = os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")
    if "--desfazer" in sys.argv:   # reverte SÓ os trechos deste patch (o outro patch no mesmo arquivo fica)
        if not copia and not travas: print("FALHA: exige as travas"); return 1
        alvo = os.path.join(copia or RAIZ, REL); raw = open(alvo, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        for a, b in reversed(TROCAS):
            if t.count(b) != 1: print(f"FALHA ao desfazer: trecho {t.count(b)}x: {b[:60]!r}"); return 1
            t = t.replace(b, a)
        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("desfeito (só este patch):", REL); return 0
    if not copia and not travas: print("FALHA: exige as travas"); return 1
    src = os.path.join(copia, REL) if copia and os.path.exists(os.path.join(copia, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 DIGO" in t: print("já aplicado"); return 0
    for a, b in TROCAS:
        n = t.count(a)
        if n != 1: print(f"FALHA: trecho {n}x: {a[:80]!r}"); return 1
        t = t.replace(a, b)
    if not copia: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", "DigoNovoVisual.cs"))
    p = os.path.join(copia or RAIZ, REL); os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", p); return 0
if __name__ == "__main__": sys.exit(main())

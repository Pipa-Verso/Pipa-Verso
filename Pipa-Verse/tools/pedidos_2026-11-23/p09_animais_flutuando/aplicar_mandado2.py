# -*- coding: utf-8 -*-
"""P09 (25/11 19:30) — D2, SÓ o Cachorro_Mandado (quem tem RaioDaRaiz = true; ninguém mais liga isso).
Medido no Play de 19:07 (medidas/p5_mandado_livre.txt, quadro do máximo): correndo a 6,1 m/s escada abaixo, o visual ficou 0,46 m
acima da raiz (yVis 4,960 × raiz 4,500) CAINDO pela gravidade (vy −3,33): ChaoMundo.Passo só desce colado até DESCIDA_COLADA 0,25 m por
quadro (ChaoMundo.cs:35,72); mais que isso vira queda livre, mais lenta que a raiz no NavMesh → +781 mm num quadro, +374 mm por passada.
O cão da missão nunca pula: com RaioDaRaiz o visual fica PRESO ao chão medido sob a raiz (sem queda livre).
Aplica sobre a D (md5 conferido). Uso: python -I aplicar_mandado2.py [--fonte DIR] [--copia DIR] | --desfazer
"""
import os, sys, hashlib, json, shutil
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
REPO = r"D:/Pipa Verse/Pipa-Verse"
AQUI = os.path.dirname(os.path.abspath(__file__))
REG = os.path.join(AQUI, "mandado2_aplicado.json")
REL = "Mundo/ApoioNoChao.cs"; MD5_FONTE = "14199c6900ff34bc218b9826d8ec8e3d"; ANTES = "antes/ApoioNoChao_D_2026-11-25_1930.cs"
M = "25/11/2026 (P09, D2: só o Cachorro_Mandado)"
def md5(b): return hashlib.md5(b).hexdigest()
def arg(n): return sys.argv[sys.argv.index(n) + 1] if n in sys.argv else None
def main():
    if "--desfazer" in sys.argv:
        reg = json.load(open(REG, encoding="utf-8"))
        if md5(open(os.path.join(RAIZ, REL), "rb").read()) != reg[REL]: print("FALHA: mudou depois do P09"); return 1
        shutil.copyfile(os.path.join(AQUI, ANTES), os.path.join(RAIZ, REL)); os.remove(REG); print("devolvido", REL); return 0
    fonte = arg("--fonte") or RAIZ; destino = arg("--copia") or RAIZ
    b = open(os.path.join(fonte, REL), "rb").read(); t = b.decode("utf-8-sig")
    if M in t: print("já aplicado"); return 0
    if md5(b) != MD5_FONTE: print("FALHA: md5", md5(b)); return 1
    a = "            if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);"
    n = ("            if (temChao && RaioDaRaiz) { yVis = chaoY; vy = 0f; }   // " + M + ": preso ao chão sob a raiz, sem queda livre (+781 mm correndo na escada)\n"
         "            else if (temChao) ChaoMundo.Passo(ref yVis, ref vy, chaoY, Time.deltaTime);")
    if t.count(a) != 1: print("FALHA: âncora", t.count(a)); return 1
    t = t.replace(a, n)
    dados = (b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + t.encode("utf-8")
    if destino == RAIZ:
        shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, ANTES))
    d = os.path.join(destino, REL); os.makedirs(os.path.dirname(d), exist_ok=True); open(d, "wb").write(dados); print("gravado", d)
    if destino == RAIZ: json.dump({REL: md5(dados)}, open(REG, "w", encoding="utf-8"))
    return 0
if __name__ == "__main__": sys.exit(main())

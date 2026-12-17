# -*- coding: utf-8 -*-
"""P04 (25/11, ordem do coordenador): devolve ao HEAD SÓ os trechos do P04 não provados no Play. Nunca toca nas linhas de 11/11 (Morador,
Objetos, EspelhoHumanoide) nem no código do T29 em LugaresCidade (só a linha do patch 7). Guarda cópia de tudo em antes_v5g/ e escreve os md5.
  - arquivos só do P04 -> conteúdo do HEAD: Avatar/PesNoChaoNpc.cs, Mundo/AgendaNpc.cs, GTA4/Populacao/OcupanteCenario.cs, Mundo/NavegacaoNpc.cs,
    EmpinarComoJogador.cs
  - Mundo/AssentoNpc.cs (novo do P04, nunca commitado) -> apagado (e o .meta)
  - Morador.cs -> só os 2 trechos do P04 (ritmo do passo de 24/11; plantarSentado de 23/11)
  - Mundo/LugaresCidade.cs -> só a linha do patch 7 (BANCO_CHEGADA_CHAO volta a 0,08)
Uso: python -I devolver_head.py --copia DIR   (ensaio: escreve a árvore resultante em DIR, para a compilação a seco)
     python -I devolver_head.py --assets      (na vaga: exige as travas; QUEM CHAMA confere play=False antes)"""
import os, sys, shutil, subprocess, hashlib
REPO = r"D:/Pipa Verse/Pipa-Verse"; RAIZ = REPO + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; REL = "PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10)
SO_P04 = ["Avatar/PesNoChaoNpc.cs", "Mundo/AgendaNpc.cs", "GTA4/Populacao/OcupanteCenario.cs", "Mundo/NavegacaoNpc.cs", "EmpinarComoJogador.cs"]
TRECHOS = {
 "Morador.cs": [
  ("                m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, 0.3f, 1.8f));   // 24/11 P04: ritmo do passo = deslocamento",
   "                m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, 0.6f, 1.8f));"),
  ("            // 23/11/2026 (P04, foto da menina dentro da cadeira do piquenique): com a cadeira JÁ medida na malha os pés descem ao" + NL +
   "            // chão (PesNoChaoNpc.PlantarNaCadeira); antes da medida, como antes (a medida amostra a pose sem esse ajuste)" + NL +
   "            pes.plantarSentado = pes.suspenso && cadeira.medidaNoVisual;" + NL, ""),
 ],
 "Mundo/LugaresCidade.cs": [
  ("        const float BANCO_CHEGADA_CHAO = 0.20f;   // 25/11/2026 (P04 patch 7): era 0,08 — o NavMesh fica 10–18 cm acima do chão real (17 lugares saíam)",
   "        const float BANCO_CHEGADA_CHAO = 0.08f;"),
 ],
}
def head(rel):
    return subprocess.run(["git", "-C", REPO, "show", "HEAD:" + REL + rel], capture_output=True).stdout
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()[:8] if os.path.exists(p) else "-"
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and "--assets" not in sys.argv: print(__doc__); return 2
    if not copia and not (os.path.isdir(REPO + "/tools/.trava_unity") and os.path.isdir(REPO + "/tools/.trava_codigo")): print("FALHA: exige as travas"); return 1
    destino = copia or RAIZ
    guarda = os.path.join(AQUI, "antes_v5g")
    for rel in SO_P04 + list(TRECHOS) + ["Mundo/AssentoNpc.cs", "Mundo/AssentoNpc.cs.meta"]:
        src = os.path.join(RAIZ, rel)
        if os.path.exists(src) and not copia: os.makedirs(os.path.dirname(os.path.join(guarda, rel)), exist_ok=True); shutil.copyfile(src, os.path.join(guarda, rel))
    for rel in SO_P04:
        b = head(rel); assert b, rel
        p = os.path.join(destino, rel); os.makedirs(os.path.dirname(p), exist_ok=True); open(p, "wb").write(b); print("HEAD:", rel, md5(p))
    for rel, trocas in TRECHOS.items():
        raw = open(os.path.join(RAIZ, rel), "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        for a, b in trocas:
            n = t.count(a)
            if n != 1: print(f"FALHA {rel}: trecho {n}x: {a[:80]!r}"); return 1
            t = t.replace(a, b)
        p = os.path.join(destino, rel); os.makedirs(os.path.dirname(p), exist_ok=True)
        open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("trechos do P04 fora:", rel, md5(p))
    if copia: open(os.path.join(copia, "_apagar.txt"), "w").write("Mundo/AssentoNpc.cs\n")
    else:
        for rel in ["Mundo/AssentoNpc.cs", "Mundo/AssentoNpc.cs.meta"]:
            p = os.path.join(RAIZ, rel)
            if os.path.exists(p): os.remove(p); print("apagado:", rel)
    return 0
if __name__ == "__main__": sys.exit(main())

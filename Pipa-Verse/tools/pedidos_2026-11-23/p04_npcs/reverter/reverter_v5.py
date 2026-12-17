# -*- coding: utf-8 -*-
"""P04 — 1º passo da V5 (ordem do coordenador 25/11: o que do patch 7 não melhorou SAI).
SAI:  sola pelo calçado (PesNoChaoNpc.MedirSolaReal: Vila 8/11 e praça seguem −15…−20 mm, nada mudou) e a subida de até 6 mm no AssentoNpc
      (Morador 01 seguiu com 176 vértices / semSolucao) → AssentoNpc volta à cópia patch7/antes (33938966…).
FICA: PlantarNaCadeira fora (Pai/Mãe do piquenique: V3 −45°/−37° fora da LEI → V4 dentro) e BANCO_CHEGADA_CHAO 0,20 (lugares aceitos 55 → 80,
      rejeitados 59 → 34) — LugaresCidade.cs não é tocado aqui.
PesNoChaoNpc = cópia patch7/antes (c1ba7873…) + SÓ a troca da chamada PlantarNaCadeira.
Uso: python -I reverter_v5.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil, hashlib
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); ANTES7 = os.path.join(os.path.dirname(AQUI), "patch7", "antes")
def md5(b): return hashlib.md5(b).hexdigest()
def novo_pes():
    raw = open(os.path.join(ANTES7, "Avatar", "PesNoChaoNpc.cs"), "rb").read()
    if md5(raw) != "c1ba7873ebf23a4be7e747a0c51eee58": raise SystemExit("FALHA: cópia patch7/antes/PesNoChaoNpc.cs mudou")
    a = "                PlantarNaCadeira();   // 23/11/2026 (P04)".encode("utf-8")
    b = "                // PlantarNaCadeira();   // 25/11/2026 (P04 patch 7, fica na V5): SAI — girava o pé para plantar (−45°/−37°, LEI −35°)  (23/11/2026 (P04)".encode("utf-8")
    if raw.count(a) != 1: raise SystemExit("FALHA: âncora do PlantarNaCadeira")
    return raw.replace(a, b)
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    pes = novo_pes(); ass = open(os.path.join(ANTES7, "Mundo", "AssentoNpc.cs"), "rb").read()
    if md5(ass) != "3393896695c6fa734c280e572067a38e": print("FALHA: cópia patch7/antes/AssentoNpc.cs mudou"); return 1
    print(f"esperado: PesNoChaoNpc {md5(pes)} | AssentoNpc {md5(ass)} | LugaresCidade não muda")
    if ensaio: return 0
    for rel, dado in (("Avatar/PesNoChaoNpc.cs", pes), ("Mundo/AssentoNpc.cs", ass)):
        dst = os.path.join(destino, rel); os.makedirs(os.path.dirname(dst), exist_ok=True)
        if destino == RAIZ:
            r = os.path.join(AQUI, "retirados_v5"); os.makedirs(r, exist_ok=True); shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(r, os.path.basename(rel)))
        open(dst, "wb").write(dado); print(f"gravado {dst} md5 {md5(dado)}")
    return 0
if __name__ == "__main__": sys.exit(main())

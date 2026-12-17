# -*- coding: utf-8 -*-
"""P04 (25/11/2026, ordem do coordenador): REVERTE o que piorou na rodada de hoje — patch 2 (sola medida na malha) e patch 4 (coxas/assento):
devolve Avatar/PesNoChaoNpc.cs e Mundo/AssentoNpc.cs às cópias tiradas às 00:42 pelo aplicar2.py, antes da 1ª escrita de hoje nesses arquivos.
FICAM: T-pose (LodPersonagens + Personagem.ModoManual/AvaliarManual, 05abbbe7a), patch 5 (Personagem.Tocar com grafo destruído) e patch 3
(deslizar: Personagem.NaturalGenies, PersonagemMovel, NavegacaoNpc, Morador, EmpinarComoJogador) — nenhum desses arquivos é tocado aqui.
Preserva: as linhas do P09 (fe025aeaa: ChaoMundo em PesNoChaoNpc) estão na cópia de 00:42; CaoDoDono.cs, ReacaoNpc.cs e CorpoLuta.cs não são tocados.
Segurança: só grava se os arquivos atuais forem exatamente os gravados hoje pelo patch 4 (md5 abaixo); os retirados vão para reverter/retirados/.
Uso: python -I reverter.py [--ensaio | --copia DIR]   (sem --ensaio/--copia grava no Assets e exige as travas)"""
import os, sys, shutil, hashlib
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); ANTES = os.path.join(os.path.dirname(AQUI), "patch2", "antes")
#            arquivo                  cópia de 00:42            md5 de hoje (pós patch 4, a retirar)   md5 esperado depois de reverter
ARQS = [("Avatar/PesNoChaoNpc.cs", "PesNoChaoNpc.cs", "ed26c9d9", "c1ba7873ebf23a4be7e747a0c51eee58"),
        ("Mundo/AssentoNpc.cs",    "AssentoNpc.cs",   "6998aea7", "3393896695c6fa734c280e572067a38e")]
def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()
def main():
    ensaio = "--ensaio" in sys.argv; destino = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else RAIZ
    if destino == RAIZ and not ensaio and not (os.path.isdir(os.path.join(TOOLS, ".trava_unity")) and os.path.isdir(os.path.join(TOOLS, ".trava_codigo"))):
        print("FALHA: exige as travas"); return 1
    for rel, nome, hoje, esperado in ARQS:
        src = os.path.join(ANTES, nome); atual = os.path.join(RAIZ, rel)
        if md5(src) != esperado: print(f"FALHA: cópia {src} mudou ({md5(src)})"); return 1
        m = md5(atual)
        if not m.startswith(hoje) and m != esperado: print(f"FALHA: {rel} atual {m} não é o de hoje ({hoje}…) — alguém mexeu; não reverto"); return 1
        print(f"conferido: {rel} atual {m[:8]} -> {esperado[:8]}")
    if ensaio: return 0
    for rel, nome, hoje, esperado in ARQS:
        dst = os.path.join(destino, rel); os.makedirs(os.path.dirname(dst), exist_ok=True)
        if destino == RAIZ:
            r = os.path.join(AQUI, "retirados"); os.makedirs(r, exist_ok=True); shutil.copyfile(os.path.join(RAIZ, rel), os.path.join(r, nome))
        shutil.copyfile(os.path.join(ANTES, nome), dst)
        print(f"revertido {dst} md5 {md5(dst)}" + ("" if md5(dst) == esperado else "  <-- DIFERENTE"))
    return 0
if __name__ == "__main__": sys.exit(main())

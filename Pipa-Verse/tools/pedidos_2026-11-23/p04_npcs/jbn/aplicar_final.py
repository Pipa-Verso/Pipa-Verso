# 25/11/2026 (JOGADOR-BIO, controle de qualidade): versão final dos dois limites.
#   LimiteTornozeloJogador.cs: limites EXATOS da lei (−20, ±60, ±45), contador CorrecoesComCruDentro, membros protegidos para o NPC.
#   Avatar/LimitePernasNpc.cs: NPC sem mover o pé (joelho em volta do eixo quadril–tornozelo; pelve inclina e os filhos voltam).
# Só com a trava do Unity e o editor FECHADO. Cópias datadas em ../antes/. Uso: python -I aplicar_final.py
import os, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.path.join(AQUI, "..", "antes")
for rel, copia in (("LimiteTornozeloJogador.cs", "LimiteTornozeloJogador_2026-11-25_antes_limite_exato.cs"), (os.path.join("Avatar", "LimitePernasNpc.cs"), "LimitePernasNpc_2026-11-25_antes_sem_mover_o_pe.cs")):
    dest = os.path.join(S, rel)
    shutil.copyfile(dest, os.path.join(ANTES, copia)); shutil.copyfile(os.path.join(AQUI, "final", os.path.basename(rel)), dest)
    print("gravado", rel)

# 26/11/2026 (ANDAR_NPCS, ordem do coordenador 04:58): "ninguém desliza" vale para o JOGADOR andando devagar.
#   MEDIDO (jbi 04:41–04:47): jogador a 0,81 m/s com o ritmo preso no piso 0,6 = pé a 0,640 m/s no platô (pé÷corpo −75 %, 23 platôs).
#   Jogador.cs:771: o piso do ritmo dos clipes de ANDAR (andar_jogador / andar) deixa de ser 0,6 e passa ao mesmo piso dos NPCs
#   (PersonagemMovel.RITMO_MIN, 0,08). O CORRER mantém 0,6…2,2. Nada mais muda no jogador; nenhum clipe novo.
#   Onde o jogador anda abaixo de ~1,56 m/s (2,6 × 0,6) no jogo: com a pipa no ar (Jogador.cs:632, andarEmpinando), no analógico/toque parcial
#   (a direção multiplica a velocidade) e nas acelerações/frenagens.
# Aplica e desfaz SÓ a própria linha, sem tocar em fim de linha (o que outro agente gravou fica). Cópia datada em ../../antes/.
# Só com a trava do Unity e o editor FECHADO.   Uso: python -I aplicar_piso_jogador.py | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Jogador.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
VELHO = "scale = Mathf.Clamp(speed / natural, 0.6f, 2.2f);"
NOVO = ('scale = Mathf.Clamp(speed / natural, a == "correr" ? 0.6f : PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 2.2f);'
        "   /* 26/11 ANDAR_NPCS: andando, o piso é o dos NPCs (0,08; era 0,6): a 0,81 m/s o pé ia a 0,64 m/s. O correr mantém 0,6 */")
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig"); aplicado = NOVO in s
if "--conferir" in sys.argv: print("APLICADO" if aplicado else "NÃO APLICADO"); sys.exit(0)
desfazer = "--desfazer" in sys.argv
if desfazer and not aplicado: print("nada a desfazer (o piso novo não está no Jogador.cs)"); sys.exit(0)
if not desfazer and aplicado: print("já aplicado — nada feito"); sys.exit(0)
de, para = (NOVO, VELHO) if desfazer else (VELHO, NOVO)
if s.count(de) != 1: print(f"PARO sem gravar nada: o trecho aparece {s.count(de)}× no Jogador.cs (esperado 1)"); sys.exit(3)
if not desfazer: os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "Jogador_2026-11-26_antes_piso_andar.cs"))
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + s.replace(de, para).encode("utf-8"))
print(("DESFEITO" if desfazer else "APLICADO") + ": 1 trecho em Jogador.cs (piso do ritmo do andar do jogador)")

# 26/11/2026 (ANDAR_NPCS, ordem do coordenador 05:25, item E): velocidade natural do andar_jogador MEDIDA.
#   Jogador.VEL_CLIPE_ANDAR_NOVO 2,6 -> 2,43 (m/s com o corpo na escala 1). Vale para o jogador e para os NPCs (Personagem.VelocidadeNatural usa a
#   mesma constante × escala desde c8d104009).
#   Por quê: jbk 05:18 (medidor de passo fixo, que repete): jogador a 2,54 m/s com ritmo 1,000 = pé levado +6,9 % (0,202 m/s, 16 platôs) -> 2,6 ÷ 1,069.
#   Pela geometria do clipe, igual no jogador e nos NPCs: 2 × abertura máxima entre os tornozelos (0,665 m na escala 1) ÷ duração do ciclo (0,5667 s)
#   = 2,35 m/s. Em ritmo baixo o medidor leu menos (+3,4 % a 0,9 m/s, +1,4 % a 1,7): a razão não é exatamente constante — por isso o Play decide.
# Aplica e desfaz SÓ a própria linha, sem tocar em fim de linha. Cópia datada em ../../antes/. Só com a trava do Unity e o editor FECHADO.
# Uso: python -I aplicar_vel_andar.py [<valor, padrão 2.43>] | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, re, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Jogador.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
VELHO = "public const float VEL_CLIPE_ANDAR_NOVO = 2.6f;"
MARCA = "   /* 26/11 ANDAR_NPCS: MEDIDA (era 2,6: o pé ia +6,9 % levado a ritmo 1; geometria do clipe 2,35) */"
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig")
m = re.search(r"public const float VEL_CLIPE_ANDAR_NOVO = ([0-9.]+)f;" + re.escape(MARCA), s)
if "--conferir" in sys.argv: print(f"APLICADO ({m.group(1)})" if m else "NÃO APLICADO"); sys.exit(0)
if "--desfazer" in sys.argv:
    if not m: print("nada a desfazer (a constante medida não está no Jogador.cs)"); sys.exit(0)
    novo = s.replace(m.group(0), VELHO)
else:
    if m: print(f"já aplicado ({m.group(1)}) — nada feito"); sys.exit(0)
    val = next((a for a in sys.argv[1:] if re.fullmatch(r"[0-9]\.[0-9]+", a)), "2.43")
    if s.count(VELHO) != 1: print(f"PARO sem gravar nada: a linha da constante aparece {s.count(VELHO)}× no Jogador.cs (esperado 1)"); sys.exit(3)
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "Jogador_2026-11-26_antes_vel_andar_2m6.cs"))
    novo = s.replace(VELHO, f"public const float VEL_CLIPE_ANDAR_NOVO = {val}f;" + MARCA)
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + novo.encode("utf-8"))
print("DESFEITO: VEL_CLIPE_ANDAR_NOVO = 2,6" if "--desfazer" in sys.argv else f"APLICADO: VEL_CLIPE_ANDAR_NOVO = {val}")

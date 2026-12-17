# 26/11/2026 (ANDAR_NPCS): PRONTO, NÃO APLICADO — troca a velocidade natural do clipe "correr" que o código usa para jogador e NPC.
#   Personagem.cs:115  NaturalGenies = { { "andar", 0.910f }, { "correr", 2.120f } }  ->  { "correr", <N>f }
#   N = o valor medido no clipe por ue/rs/natural_clipes.cs (medidas/natural_clipes.txt), só se a validação do andar_jogador passar e o deslize
#   calculado do correr for maior que 10 %. ATENÇÃO: muda a cadência da corrida do JOGADOR (aprovada pelo dono) — o relatório traz os passos por
#   segundo antes × depois. O teto do ritmo (2,2) NÃO é tocado aqui; se com N o ritmo ainda bater no teto, o relatório diz qual teto zera o deslize.
# Aplica e desfaz SÓ o próprio número, sem tocar em fim de linha. Cópia datada em ../../antes/. Só com a trava do Unity e o editor FECHADO.
# Uso: python -I aplicar_natural_genies_correr.py <N, ex. 2.85> | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, re, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
ARQ = os.path.join(S, "Personagem.cs"); BOM = bytes([0xEF, 0xBB, 0xBF])
VELHO = '{ "correr", 2.120f }'; MARCA = " /* 26/11 ANDAR_NPCS: MEDIDA no clipe (era 2,12) */"
raw = open(ARQ, "rb").read(); s = raw.decode("utf-8-sig")
m = re.search(r'\{ "correr", ([0-9.]+)f' + re.escape(MARCA) + r" \}", s)
if "--conferir" in sys.argv: print(f"APLICADO ({m.group(1)})" if m else "NÃO APLICADO"); sys.exit(0)
if "--desfazer" in sys.argv:
    if not m: print("nada a desfazer (o número medido não está no Personagem.cs)"); sys.exit(0)
    novo = s.replace(m.group(0), VELHO); msg = 'DESFEITO: NaturalGenies["correr"] = 2,12'
else:
    if m: print(f"já aplicado ({m.group(1)}) — nada feito"); sys.exit(0)
    val = next((a for a in sys.argv[1:] if re.fullmatch(r"[0-9]\.[0-9]{1,3}", a)), None)
    if val is None: print("uso: aplicar_natural_genies_correr.py <N, ex. 2.85> | --desfazer | --conferir"); sys.exit(2)
    if not 2.0 <= float(val) <= 6.0: print("PARO: N fora de 2,0…6,0"); sys.exit(3)
    if s.count(VELHO) != 1: print(f"PARO sem gravar nada: o trecho {VELHO!r} aparece {s.count(VELHO)}× no Personagem.cs (esperado 1)"); sys.exit(3)
    os.makedirs(ANTES, exist_ok=True); shutil.copyfile(ARQ, os.path.join(ANTES, "Personagem_2026-11-26_antes_natural_genies_correr.cs"))
    novo = s.replace(VELHO, '{ "correr", ' + val + "f" + MARCA + " }"); msg = f'APLICADO: NaturalGenies["correr"] = {val}'
open(ARQ, "wb").write((BOM if raw.startswith(BOM) else b"") + novo.encode("utf-8")); print(msg)

# 16/10: o scratchpad da sessão antiga (onde estava subir_escada_mao_aprovada_fonte.py) foi apagado.
# Aponta o FONTE das bases das reações para a cópia idêntica no projeto (mesmo md5 das cópias de gta4_brucos e moradores).
import glob, os
PASTA = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
NOVO = 'FONTE = r"D:\\Pipa Verse\\Pipa-Verse\\tools\\animacao\\base_subir_escada_mao_fonte.py"   # 16/10: cópia idêntica no projeto (o scratchpad antigo foi apagado)'
for f in glob.glob(os.path.join(PASTA, "base_reacao*.py")):
    L = open(f, encoding="utf-8").read().split("\n")
    n = 0
    for i, l in enumerate(L):
        if l.startswith("FONTE = r") and "subir_escada_mao_aprovada_fonte.py" in l:
            L[i] = NOVO; n += 1
    open(f, "w", encoding="utf-8").write("\n".join(L))
    print(os.path.basename(f), n)

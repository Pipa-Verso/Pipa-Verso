# I07c — confere se o índice de pisos do estado depois do i07c enxerga pontos dados (diagnóstico do conferir_c)
import os, sys
AQUI = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, AQUI)
os.environ["I07C_RODADA"] = "9"
import gerar_c as C
print("Calcadas lida de:", C.atual(C.RP_CAL))
p = C.Pisos()
for a in sys.argv[1:]:
    x, z = map(float, a.split(",")); print((x, z), p.todas(x, z))

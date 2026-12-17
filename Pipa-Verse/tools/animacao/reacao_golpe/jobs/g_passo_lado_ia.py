REACAO="passo_lado_ia"
# chama o reacao.py com REACAO (global do cabeçalho), sem deixar SystemExit derrubar o Blender
_f = "D:/Pipa Verse/Pipa-Verse/tools/animacao/reacao_golpe/reacao.py"
try:
    exec(compile(open(_f, encoding="utf-8").read(), _f, "exec"), {"__name__": "__fila__", "bpy": bpy, "REACAO": REACAO})
except SystemExit as e:
    print("PARADO (SystemExit):", e)

# 31/10/2026 — roupas das meninas (99 peças APROVADAS pelo Eduardo) para o Unity: mesmo export das Quebrada (exportar_unity.py),
# lendo o manifesto tools/roupas/unity/pecas_meninas.json (objeto(s), arquivo .blend). Para cada objeto, versão F (Esq_F) e _M
# (Esq_M) -> tools/roupas/unity/dados_meninas/<objeto>_<F|M>.json (malha em coordenadas Unity, pesos, escondeBase).
# Uso pela fila (bl.sh): sys.argv = ["b", "--", "<arquivo.blend>", "<a>", "<b>"]  (peças a..b-1 do manifesto que estão nesse .blend)
import bpy, sys, os, json, importlib, time
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import exportar_unity as EU; importlib.reload(EU)
EU.SAIDA = r"D:/Pipa Verse/Pipa-Verse/tools/roupas/unity/dados_meninas/"
M = r"D:/Pipa Verse/Pipa-Verse/Roupas/Meninas/"
LISTA = json.load(open(r"D:/Pipa Verse/Pipa-Verse/tools/roupas/unity/pecas_meninas.json", encoding="utf-8"))
args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
arq = args[0] if args else 'Conjuntos_Ali.blend'
a = int(args[1]) if len(args) > 1 else 0
b = int(args[2]) if len(args) > 2 else len(LISTA)
alvo = M + arq
if os.path.normpath(bpy.data.filepath) != os.path.normpath(alvo):
    bpy.ops.wm.save_mainfile(); bpy.ops.wm.open_mainfile(filepath=alvo)
t0 = time.time(); ok = falhas = 0
for k in range(a, min(b, len(LISTA))):
    p = LISTA[k]
    if p['arquivo'] != arq: continue
    cabeca = p['categoria'] == 'Hat'   # lenço: como os bonés, sem recorte da cabeça
    for obj in p['objetos']:
        for n, s in ((obj, 'F'), (obj + '_M', 'M')):
            try:
                r = EU.exportar_peca(n, s, cabeca=cabeca); ok += 1
                print('EXP', k, n, s, r)
            except Exception as e:
                import traceback; falhas += 1; print('FALHOU', k, n, repr(e)); traceback.print_exc()
print(f'FIM {arq} {a}..{b}: {ok} arquivos, {falhas} falhas, {time.time() - t0:.0f} s')

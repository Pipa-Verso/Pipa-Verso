# Fila do Blender do SKATE (14/10/2026), separada das outras sessões.
# Abrir: blender.exe <arquivo.blend> --python tools/blender_fila.py
# Cada .py deixado em tools/animacao/fila/ roda dentro do Blender visível;
# a saída (print e erros) vai para o mesmo nome com .txt, e o viewport redesenha.
import bpy, os, io, sys, traceback, contextlib

PASTA = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fila_skate")
os.makedirs(PASTA, exist_ok=True)


def _redesenhar():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            a.tag_redraw()


def _rodar():
    try:
        nomes = sorted(n for n in os.listdir(PASTA) if n.endswith(".py"))
    except OSError:
        return 0.5
    for n in nomes:
        caminho = os.path.join(PASTA, n)
        try:
            with open(caminho, encoding="utf-8") as f:
                codigo = f.read()
        except OSError:
            continue
        saida = io.StringIO()
        with contextlib.redirect_stdout(saida):
            try:
                exec(compile(codigo, caminho, "exec"), {"__name__": "__fila__", "bpy": bpy})
                print("OK")
            except Exception:
                traceback.print_exc(file=saida)
        with open(caminho[:-3] + ".txt", "w", encoding="utf-8") as f:
            f.write(saida.getvalue())
        try: os.replace(caminho, caminho + ".feito")
        except OSError: pass                                   # 17/10: arquivo apagado durante a execução não derruba a fila
        _redesenhar()
    return 0.5


bpy.app.timers.register(_rodar, first_interval=1.0, persistent=True)
print("fila_blender ativa em", PASTA)

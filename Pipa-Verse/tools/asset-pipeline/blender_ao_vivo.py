"""Ponte ao vivo: executa, dentro do Blender aberto (GUI), os passos .py que
chegarem em tools/asset-pipeline/_fila_blender/. Cada passo roda no thread
principal, a viewport atualiza na hora e o resultado vai para <passo>.log.

    blender --python blender_ao_vivo.py
"""
import bpy
import os
import io
import traceback
import contextlib

FILA = os.path.join(os.path.dirname(os.path.abspath(__file__)), '_fila_blender')
os.makedirs(FILA, exist_ok=True)
CONTEXTO = {'bpy': bpy}


def redesenhar():
    for janela in bpy.context.window_manager.windows:
        for area in janela.screen.areas:
            area.tag_redraw()


def processar_fila():
    for nome in sorted(os.listdir(FILA)):
        if not nome.endswith('.py'):
            continue
        caminho = os.path.join(FILA, nome)
        codigo = open(caminho, encoding='utf-8').read()
        os.remove(caminho)
        saida = io.StringIO()
        with contextlib.redirect_stdout(saida):
            try:
                exec(compile(codigo, nome, 'exec'), CONTEXTO)
                print('[OK]')
            except Exception:
                traceback.print_exc(file=saida)
                print('[ERRO]')
        with open(os.path.join(FILA, nome[:-3] + '.log'), 'w', encoding='utf-8') as f:
            f.write(saida.getvalue())
        redesenhar()
        break  # um passo por tick, para a interface respirar entre passos
    return 0.5


bpy.app.timers.register(processar_fila, first_interval=1.0, persistent=True)
print('[ao vivo] ouvindo', FILA)

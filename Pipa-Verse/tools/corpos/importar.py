# 29/10/2026 — corpos base do avatar (menino x menina) com diferença física de verdade.
# Traz o corpo base feminino e o masculino do catálogo próprio duas vezes: "antes" (como está no jogo) e "novo" (onde formas.py mexe).
# Fileira, da esquerda para a direita: Menino_antes, Menino_novo, Menina_nova, Menina_antes.
import sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/roupas")
import importar_pecas as ip; importlib.reload(ip)
import bpy

BASE = {True: "AvatarBase/recmdZ4c4ENEO817", False: "AvatarBase/recmDqoKYpEG1TQV"}
FILA = [("Menino_antes", True, -1.5), ("Menino_novo", True, -0.5), ("Menina_nova", False, 0.5), ("Menina_antes", False, 1.5)]

for nome, masc, x in FILA:
    ip.MUNDO.clear()
    objs = ip.importar(BASE[masc], nome, masc)
    ao = ip.esqueleto(objs, "Esq_" + nome, (x, 0, 0))
    ao.show_in_front = False
    print(nome, len(objs), 'partes')

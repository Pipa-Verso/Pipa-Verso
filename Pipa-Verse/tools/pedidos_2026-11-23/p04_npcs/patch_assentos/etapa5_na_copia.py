# -*- coding: utf-8 -*-
"""P04: aplica os trechos da etapa 5 do T29 (LugaresCidade.cs, tabela dos bancos medida na malha) numa CÓPIA, para a compilação a
seco junto com o patch do P04. Não grava nada em Assets. Uso: python etapa5_na_copia.py <pasta Scripts da cópia>"""
import os, sys, importlib.util
E5 = r"D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t29_banco_npc/etapa5/aplicar.py"
spec = importlib.util.spec_from_file_location("etapa5", E5); m = importlib.util.module_from_spec(spec)
sys_argv = sys.argv; sys.argv = [E5, "--conferir"]
spec.loader.exec_module(m)
sys.argv = sys_argv
dst = os.path.join(sys.argv[1], "Mundo", "LugaresCidade.cs")
src = m.ARQ["Lugares"]
raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
for chave, a, b in m.E:
    a = a.replace("\r\n", "\n"); b = b.replace("\r\n", "\n")
    n = t.count(a)
    if n != 1: print("FALHA trecho", n, a[:70]); sys.exit(1)
    t = t.replace(a, b)
os.makedirs(os.path.dirname(dst), exist_ok=True)
open(dst, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace("\n", "\r\n") if crlf else t)
print("etapa 5 na cópia:", dst, len(m.E), "trechos")

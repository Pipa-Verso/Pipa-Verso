# 26/11/2026 (ANDAR_NPCS): tira da fila oficial a linha que começa pelo rótulo dado (quando o roteiro pega a trava). Não mexe nas outras linhas.
# Uso: python -I jbr_fila.py <RÓTULO>      ex.: ANDAR7_CORRIDA
import sys
p = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/fila_trava.txt"; rot = sys.argv[1].encode("utf-8")
try:
    raw = open(p, "rb").read(); nl = b"\r\n" if b"\r\n" in raw else b"\n"
    linhas = raw.split(nl); fica = [l for l in linhas if not l.lstrip(b"\xef\xbb\xbf").startswith(rot)]
    if len(fica) != len(linhas): open(p, "wb").write(nl.join(fica)); print("linha tirada da fila")
    else: print("sem essa linha na fila")
except OSError as e:
    print("fila:", e)

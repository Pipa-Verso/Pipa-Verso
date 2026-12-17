# 26/11/2026 (ANDAR_NPCS): tira da fila oficial a linha ANDAR3_NPCS quando o jbp_tudo.sh pega a trava. Não mexe nas outras linhas.
p = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/fila_trava.txt"
try:
    raw = open(p, "rb").read(); nl = b"\r\n" if b"\r\n" in raw else b"\n"
    linhas = raw.split(nl); fica = [l for l in linhas if not l.lstrip(b"\xef\xbb\xbf").startswith(b"ANDAR3_NPCS")]
    if len(fica) != len(linhas): open(p, "wb").write(nl.join(fica)); print("linha ANDAR3_NPCS tirada da fila")
    else: print("sem linha ANDAR3_NPCS na fila")
except OSError as e:
    print("fila:", e)

# t02: aplica as trocas exatas (trocas.json, tiradas de antes/ x copia) no Pedalar.cs vivo, relido do disco; mantém BOM e CRLF
import io, json, sys
P = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Pedalar.cs"
D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/"
desfazer = len(sys.argv) > 1 and sys.argv[1] == "desfazer"
t = io.open(P, encoding="utf-8", newline="").read(); crlf = "\r\n" in t
for tag, old, new in json.load(io.open(D + "trocas.json", encoding="utf-8")):
    if desfazer: old, new = new, old
    if crlf: old = old.replace("\n", "\r\n").replace("\r\r", "\r"); new = new.replace("\n", "\r\n").replace("\r\r", "\r")
    if t.count(new) == 1 and t.count(old) == 0: print("ja aplicado"); continue
    assert t.count(old) == 1, ("nao achei 1x", old[:80], t.count(old))
    t = t.replace(old, new)
io.open(P, "w", encoding="utf-8", newline="").write(t); print("ok", "desfeito" if desfazer else "aplicado")

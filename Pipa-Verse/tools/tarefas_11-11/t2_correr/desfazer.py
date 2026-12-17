# Desfaz a tarefa 2: tira só os trechos dela da versão atual de Assets e apaga os arquivos novos.
import os, io
S = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Scripts"
R = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets\PipaVerse\Resources\Hud"
T = os.path.dirname(os.path.abspath(__file__))

def ler(p):
    b = open(p, "rb").read(); bom = b.startswith(b"\xef\xbb\xbf")
    return (b[3:] if bom else b).decode("utf-8"), bom

for nome in ["Jogo.cs", os.path.join("UI", "HudUI.cs"), os.path.join("UI", "BalaoCartoon.cs")]:
    p = os.path.join(S, nome); txt, bom = ler(p)
    antes, _ = ler(os.path.join(T, "antes", os.path.basename(nome)))
    novo, _ = ler(os.path.join(T, "novo", "Scripts", nome))
    # troca o trecho novo pelo antigo (linha a linha, pelo diff entre as cópias)
    import difflib
    a = antes.replace("\r\n", "\n").split("\n"); n = novo.replace("\r\n", "\n").split("\n")
    crlf = "\r\n" in txt; cur = txt.replace("\r\n", "\n")
    for op, i1, i2, j1, j2 in difflib.SequenceMatcher(None, a, n).get_opcodes():
        if op == "equal": continue
        blocoNovo = "\n".join(n[j1:j2]); blocoAntigo = "\n".join(a[i1:i2])
        if op == "insert": cur = cur.replace(blocoNovo + "\n", "", 1)
        else: cur = cur.replace(blocoNovo, blocoAntigo, 1)
    if crlf: cur = cur.replace("\n", "\r\n")
    open(p, "wb").write((b"\xef\xbb\xbf" if bom else b"") + cur.encode("utf-8"))
for p in [os.path.join(S, "UI", "DicaControle.cs"), os.path.join(S, "JogoDicaCorrer.cs"), os.path.join(R, "dicas_controle.json")]:
    for q in (p, p + ".meta"):
        if os.path.exists(q): os.remove(q)
print("DESFEITO")

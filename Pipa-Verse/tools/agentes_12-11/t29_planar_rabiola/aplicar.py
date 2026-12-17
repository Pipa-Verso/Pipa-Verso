# t29: tira a rabiola do planador — troca a ÚNICA chamada AtualizarRabiola(); no Planador.cs vivo, relido do disco
# (mantém BOM/CRLF). Uso: python aplicar.py  |  python aplicar.py desfazer
import io, sys
P = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Planador.cs"
OLD = "            AtualizarRabiola();\n"
NEW = ("            // 12/11/2026 (t29, Eduardo: \"quando a gente está planando, vamos tirar essa rabiola, porque ela buga\"): a pipa do\n"
       "            // planador NÃO tem rabiola (não é criada); ao sair do planar a pipa normal (Pipa.cs) segue com a dela\n")
desfazer = len(sys.argv) > 1 and sys.argv[1] == "desfazer"
t = io.open(P, encoding="utf-8", newline="").read(); crlf = "\r\n" in t
old, new = (NEW, OLD) if desfazer else (OLD, NEW)
if crlf: old = old.replace("\n", "\r\n"); new = new.replace("\n", "\r\n")
if t.count(new) == 1 and t.count(old) == 0: print("ja estava", "desfeito" if desfazer else "aplicado"); sys.exit(0)
if t.count(old) != 1: print("NAO achei 1x a chamada (", t.count(old), "x) — nada feito"); sys.exit(2)
io.open(P, "w", encoding="utf-8", newline="").write(t.replace(old, new)); print("ok", "desfeito" if desfazer else "aplicado")

#!/bin/bash
# T7 13/12: leva ao Assets só as 2 linhas do Digo no online (Jogo.cs:135, JogoDigoPraca.cs:32), relendo o disco com a trava de cada
# arquivo. Se o arquivo do disco mudou desde a cópia (outra tarefa), refaz a edição sobre o disco de agora. Cópia antes em antes_*.cs.
set -u; cd "$(dirname "$0")"; TR=../../travas; A="D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
for f in Jogo.cs JogoDigoPraca.cs; do mkdir "$TR/$f" 2>/dev/null || { echo "TRAVA OCUPADA $f"; ls "$TR"; exit 1; }; done
solta() { rmdir "$TR/Jogo.cs" "$TR/JogoDigoPraca.cs"; }
for f in Jogo.cs JogoDigoPraca.cs; do cp -p "$A/$f" "antes_${f}"; done
python - "$A" <<'PY' || { solta; exit 1; }
import io, sys
A = sys.argv[1]
def rep(f, pares):
    b = io.open(A + "/" + f, "rb").read(); bom = b[:3] == b"\xef\xbb\xbf"; s = b.decode("utf-8-sig"); nl = "\r\n" if "\r\n" in s else "\n"
    for a, n in pares:
        if s.count(a) != 1: raise SystemExit("NAO ACHEI 1x em %s: %s" % (f, a[:60]))
        s = s.replace(a, n.replace("\n", nl))
    io.open(A + "/" + f, "wb").write((b"\xef\xbb\xbf" if bom else b"") + s.encode("utf-8"))
    print("gravado", f)
rep("Jogo.cs", [("            if (digo != null && ModoJogo.Online) { digo.SetActive(false); digo = null; }",
  "            // 13/12/2026 (T7, Eduardo: \"o digo fica só na porra da praça do vento\"): no online ele também existe, só como NPC da praça\n            // (JogoDigoPraca.cs); sem missão, marcador nem HUD, igual aos outros moradores que já aparecem no online")])
rep("JogoDigoPraca.cs", [("    /// O online não tem o Digo (Jogo.cs desliga o objeto).", "    /// 13/12/2026: vale também no online (o modo do jogador desde o lobby da T3): lá ele é só este NPC da praça."),
  ("(chamado com os marcadores de missão; o online não tem o Digo)", "(chamado com os marcadores de missão; história e online)"),
  ("if (digoPracaLigado || ModoJogo.Online) return;", "if (digoPracaLigado) return;")])
PY
for f in Jogo.cs JogoDigoPraca.cs; do echo "== $f"; diff "antes_$f" "$A/$f"; done
solta; echo "travas soltas $(date +%T)"

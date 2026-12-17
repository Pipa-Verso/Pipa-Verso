# -*- coding: utf-8 -*-
"""P09 (26/11) — chave estática TEMPORÁRIA no CaoDoDono para medir o teto do passo 2,4 × 3,6 no MESMO Play (ordem do coordenador).
A mudança de 23/11 (P04: passo pela velocidade real do agente, teto 2,4 → 3,6) entrou no commit a6bca27b6 do P09 sem medida.
  aplica:      python -I aplicar_teto.py            → TETO_PASSO (público, estático, 3,6) no lugar do 3,6f (cópia antes/CaoDoDono_teto_2026-11-26.cs)
  fica 3,6:    python -I aplicar_teto.py --fica36   → devolve a cópia (a versão de 23/11, teto 3,6, sem a chave)
  volta 2,4:   python -I aplicar_teto.py --volta24  → a versão de antes de a6bca27b6 (git show a6bca27b6^, teto 2,4)
Só com as travas.
"""
import os, sys, hashlib, shutil, subprocess
REPO = r"D:/Pipa Verse/Pipa-Verse"; REL = "PipaVerse-Unity63/Assets/PipaVerse/Scripts/Mundo/PovoarArena/CaoDoDono.cs"
AQUI = os.path.dirname(os.path.abspath(__file__)); COPIA = os.path.join(AQUI, "antes/CaoDoDono_teto_2026-11-26.cs")
MD5_23_11 = "17591e1bdff968b334fe3b1f6f358bf0"
def md5(b): return hashlib.md5(b).hexdigest()
def main():
    seco = "--copia" in sys.argv
    alvo = os.path.join(sys.argv[sys.argv.index("--copia") + 1], "Mundo/PovoarArena/CaoDoDono.cs") if seco else os.path.join(REPO, REL)
    t_ = os.path.join(REPO, "tools")
    if not seco and not (os.path.isdir(os.path.join(t_, ".trava_unity")) and os.path.isdir(os.path.join(t_, ".trava_codigo"))): print("FALHA: exige as travas"); return 1
    if "--fica36" in sys.argv: shutil.copyfile(COPIA, alvo); print("devolvido (3,6, versão de 23/11)"); return 0
    if "--volta24" in sys.argv:
        dados = subprocess.run(["git", "-C", REPO, "show", "a6bca27b6^:" + REL], capture_output=True).stdout
        if not dados: print("FALHA: git show"); return 1
        open(alvo, "wb").write(dados); print("devolvido (2,4, antes de a6bca27b6)", md5(dados)); return 0
    b = open(alvo, "rb").read(); t = b.decode("utf-8-sig")
    if "TETO_PASSO" in t: print("já aplicado"); return 0
    if md5(b) != MD5_23_11: print("FALHA: CaoDoDono.cs mudou desde 26/11 (md5 " + md5(b) + ")"); return 1
    crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
    a1 = "    public class CaoDoDono : MonoBehaviour\n    {\n"; a2 = "0.5f, 3.6f)"
    if t.count(a1) != 1 or t.count(a2) != 1: print("FALHA: âncora"); return 1
    t = t.replace(a1, a1 + "        /// <summary>26/11/2026 (P09, TEMPORÁRIO): teto do passo (2,4 × 3,6) medido no mesmo Play; sai no fim da medida.</summary>\n        public static float TETO_PASSO = 3.6f;\n")
    t = t.replace(a2, "0.5f, TETO_PASSO)")
    if crlf: t = t.replace("\n", "\r\n")
    if not seco: shutil.copyfile(alvo, COPIA)
    open(alvo, "wb").write((b"\xef\xbb\xbf" if b.startswith(b"\xef\xbb\xbf") else b"") + t.encode("utf-8")); print("gravado", alvo); return 0
if __name__ == "__main__": sys.exit(main())

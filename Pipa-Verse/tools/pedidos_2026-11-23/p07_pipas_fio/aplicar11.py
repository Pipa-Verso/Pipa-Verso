# -*- coding: utf-8 -*-
"""P04_PELE_BRACO_2 (25/11): mão × carretel quando a pose calculada não está ligada (criança longe e os 0,25 s da entrada da pose):
CarretelNaMao.cs (ramo "puxador no punho") põe o eixo do carretel passando pelo CENTRO da mão (mao.Centro + eixo × 0,42 do
comprimento) → a malha da mão fica 14,7–15,9 mm DENTRO do carretel (medido no modo CRU, com o clipe original: CRU4_Vitor 15,9 mm,
ANTES de qualquer mudança no braço — não foi o +14°). Correção: só para NPC (jogador == null), o carretel anda AjustePegadaNpc
(unidades locais do piv, escala junto com a criança) — o valor é MEDIDO no Play (p07_medir: "PEGADA") e posto por p07_pegada.cs;
este script grava o campo e o uso (valor padrão zero) e, com --valor=x,y,z, grava o valor medido como padrão.
Reversível: --desfazer. SÓ com a trava do código, fora do Play."""
import os, sys, shutil, datetime, re
F = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/CarretelNaMao.cs"
AQ = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv; VAL = next((a.split("=")[1] for a in sys.argv if a.startswith("--valor=")), None)
DECL_V = "        public class CarretelNaMao : MonoBehaviour, IPoseVisual\n    {\n"
USO_V = "            piv.SetPositionAndRotation(mao.Centro + eixo * (comprimento * 0.42f), Quaternion.LookRotation(mao.Dedos, eixo));\n"
def decl(v): return (f"        /// <summary>25/11/2026 (P04_PELE_BRACO_2): NPC sem a pose calculada — o carretel sai de dentro da mão (medido no Play, p07_medir\n"
                     f"        /// \"PEGADA\"), em unidades locais do piv (escala junto com a criança). Jogador: não muda.</summary>\n"
                     f"        public static Vector3 AjustePegadaNpc = new Vector3({v});\n")
USO_N = USO_V + "            if (jogador == null && AjustePegadaNpc != Vector3.zero) piv.position += piv.TransformVector(AjustePegadaNpc);   // 25/11 (P04_PELE_BRACO_2)\n"
raw = open(F, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
alvo_decl = "    public class CarretelNaMao : MonoBehaviour, IPoseVisual\n    {\n"
if DESF:
    t2 = re.sub(r"        /// <summary>25/11/2026 \(P04_PELE_BRACO_2\).*?public static Vector3 AjustePegadaNpc = new Vector3\([^)]*\);\n", "", t, flags=re.S).replace(USO_N, USO_V)
elif "AjustePegadaNpc" in t:
    if VAL is None: print("já aplicado"); sys.exit(0)
    t2 = re.sub(r"public static Vector3 AjustePegadaNpc = new Vector3\([^)]*\);", f"public static Vector3 AjustePegadaNpc = new Vector3({VAL});", t)
else:
    if t.count(alvo_decl) != 1 or t.count(USO_V) != 1: print("NADA GRAVADO: âncoras", t.count(alvo_decl), t.count(USO_V)); sys.exit(1)
    v = VAL or "0f, 0f, 0f"
    t2 = t.replace(alvo_decl, alvo_decl + decl(v)).replace(USO_V, USO_N)
if SECO: print("[seco] ok, mudou:", t2 != t); sys.exit(0)
os.makedirs(A, exist_ok=True); shutil.copy2(F, os.path.join(A, f"CarretelNaMao_antes_{'desfazer11' if DESF else 'aplicar11'}_{C}.cs"))
if crlf: t2 = t2.replace("\n", "\r\n")
open(F, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t2)
print("desfeito" if DESF else f"aplicado (AjustePegadaNpc = {VAL or 'zero'})")

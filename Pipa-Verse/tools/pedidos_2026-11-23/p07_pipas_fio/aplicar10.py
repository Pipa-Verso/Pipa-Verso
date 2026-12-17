# -*- coding: utf-8 -*-
"""P07 / P04_PELE_BRACO_2 (25/11): a criança que deixou a pipa cair do fio vai buscar (Missao.AtualizarPerseguicoes: até 45 s de
perseguição), pega a MESMA pipa (k.Pegar) e volta ao posto andando (movel.Ir(posto, 2,4 m/s, aoChegar → AoCortar(true) → relança a
mesma pipa em 7 s). Caso em que NUNCA voltava: o aoChegar só é chamado pelo PersonagemMovel.Update quando o agente está na malha de
navegação e chega; fora da malha (Update sai cedo em !agente.isOnNavMesh) ou caminho que nunca termina, a criança fica "voltando"
para sempre e a pipa nunca volta ao ar. Correção: tempo-limite de 40 s na volta — passou, termina a volta ali mesmo (para, toca
"pipa_parado", AoCortar(true)), a pipa sobe do lugar onde ela está.
Reversível: --desfazer. SÓ com a trava do código, fora do Play."""
import os, sys, shutil, datetime
F = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Demo/Missao.cs"
AQ = os.path.dirname(os.path.abspath(__file__)); A = os.path.join(AQ, "antes"); C = datetime.datetime.now().strftime("%Y-%m-%d_%H%M")
SECO = "--seco" in sys.argv; DESF = "--desfazer" in sys.argv
E = [("            public bool correndo, voltando;\n",
      "            public bool correndo, voltando;\n            /// <summary>25/11 (P07): segundos voltando ao posto depois de pegar a pipa (tempo-limite VOLTA_MAX).</summary>\n            public float voltandoT;\n"),
     ("                if (!v.correndo || v.voltando) continue;\n                // abaixa e pega a pipa caída",
      "                // 25/11 (P07): fora da malha de navegação o PersonagemMovel nunca chama o aoChegar — a volta ao posto tem tempo-limite\n"
      "                if (v.correndo && v.voltando) { v.voltandoT += dt; if (v.voltandoT > VOLTA_MAX) { v.voltandoT = 0f; v.movel.Parar(); v.movel.aoChegar = null; v.movel.animParado = \"pipa_parado\"; v.movel.travaAnim = true; v.correndo = false; v.voltando = false; v.bot.AoCortar(true); } continue; }\n"
      "                v.voltandoT = 0f;\n"
      "                if (!v.correndo) continue;\n                // abaixa e pega a pipa caída"),
     ("        void AtualizarPerseguicoes(float dt)\n",
      "        const float VOLTA_MAX = 40f;   // 25/11 (P07): s; a volta mais longa medida foi ~25 s\n        void AtualizarPerseguicoes(float dt)\n")]
raw = open(F, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", "\n")
for de, para in E:
    a, b = (para, de) if DESF else (de, para)
    if t.count(a) != 1: print(f"NADA GRAVADO: âncora {t.count(a)}× ({a[:60]!r})"); sys.exit(1)
    t = t.replace(a, b)
if SECO: print("[seco] âncoras ok"); sys.exit(0)
os.makedirs(A, exist_ok=True); shutil.copy2(F, os.path.join(A, f"Missao_antes_{'desfazer10' if DESF else 'aplicar10'}_{C}.cs"))
if crlf: t = t.replace("\n", "\r\n")
open(F, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t)
print("desfeito" if DESF else "aplicado: tempo-limite de 40 s na volta ao posto")

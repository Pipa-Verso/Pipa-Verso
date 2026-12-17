# -*- coding: utf-8 -*-
"""P04 FIX4 (25/11 16:45): TORNOZELO DO JOGADOR não agia (andar −7…+67° antes = depois). Causa: o JogoDemo põe o PoseCalculadaGenies (ordem 20000)
no avatar do jogador, e ele reescreve os ossos DEPOIS do PesNoChao (10001) — o limite rodava e era apagado (o mesmo dos empinadores, FIX3).
Correção: componente novo LimiteTornozeloJogador (ordem 20100, um MonoBehaviour no arquivo) chama PesNoChao.LimitarTornozelos depois da pose;
o PesNoChao.Configurar liga o componente sozinho no avatar visível (no motor, sem humanoide, o limite não faz nada).
Uso: python -I aplicar_fix4.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10)
NOVO = ("using UnityEngine;" + NL + NL + "namespace PipaVerse" + NL + "{" + NL +
        "    /// <summary>25/11/2026 (P04 FIX4): LEI do tornozelo (−35…+20°) no JOGADOR DEPOIS da pose calculada (PoseCalculadaGenies, 20000), que reescreve" + NL +
        "    /// os ossos depois do PesNoChao (10001) e apagava o limite. Só chama PesNoChao.LimitarTornozelos (gira só o pé, o mínimo).</summary>" + NL +
        "    [DefaultExecutionOrder(20100)]" + NL +
        "    public class LimiteTornozeloJogador : MonoBehaviour" + NL + "    {" + NL +
        "        public PesNoChao pes;" + NL +
        "        void LateUpdate() { if (pes != null && pes.isActiveAndEnabled) pes.LimitarTornozelos(); }" + NL +
        "    }" + NL + "}" + NL)
TROCA = ("            anTz = humanoide; neutroTz = null;   // 25/11/2026 (P04 TORNOZELO_JOGADOR)" + NL,
         "            anTz = humanoide; neutroTz = null;   // 25/11/2026 (P04 TORNOZELO_JOGADOR)" + NL +
         "            if (humanoide != null) { var lt = GetComponent<LimiteTornozeloJogador>(); if (lt == null) lt = gameObject.AddComponent<LimiteTornozeloJogador>(); lt.pes = this; }   // P04 FIX4: depois da pose calculada" + NL)
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    dst = copia or RAIZ; alvo = os.path.join(dst, "PesNoChao.cs"); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, "PesNoChao.cs")
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX4" not in t:
        if t.count(TROCA[0]) != 1: print("FALHA: âncora do PesNoChao"); return 1
        t = t.replace(TROCA[0], TROCA[1])
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t)
    open(os.path.join(dst, "LimiteTornozeloJogador.cs"), "w", encoding="utf-8").write(NOVO); print("gravado PesNoChao.cs + LimiteTornozeloJogador.cs em", dst); return 0
if __name__ == "__main__": sys.exit(main())

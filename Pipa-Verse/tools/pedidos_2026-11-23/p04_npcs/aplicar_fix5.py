# -*- coding: utf-8 -*-
"""P04 FIX5 (25/11 17:00), causas achadas nos arquivos do Play final3 (sem Unity):
 (1) EMPINADORES +4…+12 mm (7 de 10 acima de +8): o dedo do calçado ganhava a MESMA diferença do calcanhar (solaDedo += maior − solaPe). O
     calçado é mais grosso no calcanhar que na ponta (drop do tênis): a folga do dedo saía pequena demais e o Min(...) subia o corpo
     ~1 cm. Agora a sola do dedo é medida na malha, como a do calcanhar: osso LeftToes na ligação − vértice mais baixo dos ossos LeftToe*.
 (2) FolgaDoCiclo chamada 2x no mesmo quadro (LateUpdate 10050 + depois da pose, FIX3): na 2ª a base não andou -> v = 0 -> "não correndo"
     e a janela da corrida zerava. Agora a 2ª chamada do quadro reusa o estado da 1ª.
Uso: python -I aplicar_fix5.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
TROCAS = [
 ("        bool correndoQ; readonly bool[] trava = new bool[2];",
  "        int quadroCiclo = -1;   // 25/11/2026 (P04 FIX5)" + NL + "        bool correndoQ; readonly bool[] trava = new bool[2];"),
 ("            var b = transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f);" + NL,
  "            if (Time.frameCount == quadroCiclo)   // P04 FIX5: 2ª chamada no quadro (depois da pose): mesmo estado, sem v = 0" + NL +
  "            {" + NL +
  "                if (!correndoQ) return f; float m2 = f;" + NL +
  "                for (int k = 0; k < janN; k++) if (Time.time - janT[k] <= 0.45f && janF[k] < m2) m2 = janF[k];" + NL +
  "                return m2;" + NL +
  "            }" + NL +
  "            quadroCiclo = Time.frameCount;" + NL +
  "            var b = transform.position; float dt = Mathf.Max(Time.deltaTime, 1e-4f);" + NL),
 ("            float maior = -1f;" + NL + "            foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(true))" + NL,
  "            float maior = -1f, maiorDedo = -1f;   // P04 FIX5: a ponta do calçado medida à parte (calcanhar mais grosso que a ponta)" + NL +
  "            var tDedo = anim.GetBoneTransform(HumanBodyBones.LeftToes); string nDedo = tDedo != null ? (tDedo.name.EndsWith(\"Bind\") ? tDedo.name.Substring(0, tDedo.name.Length - 4) : tDedo.name) : null;" + NL +
  "            foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(true))" + NL),
 ("                int iPe = -1; var ehPe = new bool[bs.Length];" + NL,
  "                int iPe = -1, iDedo = -1; var ehPe = new bool[bs.Length]; var ehDedo = new bool[bs.Length];" + NL),
 ("                    if (n == \"LeftFoot\") iPe = i;" + NL,
  "                    if (n == \"LeftFoot\") iPe = i;" + NL +
  "                    if (nDedo != null && n == nDedo) iDedo = i; ehDedo[i] = n.StartsWith(\"LeftToe\");" + NL),
 ("                float prof = (ossoY - menor) * Mathf.Abs(r.transform.lossyScale.y);" + NL + "                if (prof > maior) maior = prof;" + NL,
  "                float prof = (ossoY - menor) * Mathf.Abs(r.transform.lossyScale.y);" + NL + "                if (prof > maior) maior = prof;" + NL +
  "                if (iDedo >= 0)" + NL +
  "                {" + NL +
  "                    float dedoY = bp[iDedo].inverse.GetColumn(3).y, menorD = float.PositiveInfinity;" + NL +
  "                    for (int i = 0; i < vs.Length; i++) if (bw[i].boneIndex0 < ehDedo.Length && ehDedo[bw[i].boneIndex0] && vs[i].y < menorD) menorD = vs[i].y;" + NL +
  "                    if (!float.IsInfinity(menorD)) { float pd = (dedoY - menorD) * Mathf.Abs(r.transform.lossyScale.y); if (pd > maiorDedo) maiorDedo = pd; }" + NL +
  "                }" + NL),
 ("            SolaCalcado = maior;" + NL + "            if (maior < 0.03f || maior > 0.20f || maior <= solaPe) return;" + NL +
  "            float d = maior - solaPe; solaPe = maior; if (solaDedo >= 0f) solaDedo += d;" + NL,
  "            SolaCalcado = maior; SolaCalcadoDedo = maiorDedo;" + NL +
  "            if (solaDedo >= 0f && maiorDedo > solaDedo && maiorDedo < 0.15f) solaDedo = maiorDedo;   // P04 FIX5: a ponta medida, não a diferença do calcanhar" + NL +
  "            if (maior < 0.03f || maior > 0.20f || maior <= solaPe) return;" + NL +
  "            solaPe = maior;" + NL),
 ("        [System.NonSerialized] public float SolaCalcado = -1f;" + NL,
  "        [System.NonSerialized] public float SolaCalcado = -1f;" + NL +
  "        /// <summary>P04 FIX5: sola sob a ponta do calçado (osso LeftToes na ligação − vértice mais baixo da ponta), m.</summary>" + NL +
  "        [System.NonSerialized] public float SolaCalcadoDedo = -1f;" + NL),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX5" in t: print("já aplicado"); return 0
    for a, b in TROCAS:
        if t.count(a) != 1: print(f"FALHA: trecho {t.count(a)}x: {a[:80]!r}"); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", alvo); return 0
if __name__ == "__main__": sys.exit(main())

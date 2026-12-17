# -*- coding: utf-8 -*-
"""P04 SOLA (25/11/2026), sobre o HEAD do PesNoChaoNpc (pós-devolução). Causa medida nos despejos de pele (medidas/pele_antes_*.json, pose de
ligação = em pé, pés no chão): o Calibrar (PesNoChaoNpc.cs:71–72) põe o tornozelo a 0,11 × perna acima do chão = a altura do PÉ DESCALÇO
(AvatarBase: 63 mm × 0,11·perna 63 mm; 70 × 67 mm), mas o calçado do Genies é mais fundo (WardrobeGear_9677…: 79 mm, +16; WardrobeGear_recUs2…:
101 mm, +34) -> a sola do calçado fica 16–34 mm DENTRO do chão (censos: −15…−33 mm em quem está em pé).
Correção: depois do Calibrar, SolaDoCalcado() mede a sola na PRÓPRIA MALHA, na pose de ligação (não depende da pose: o empinador nunca fica com os pés
nivelados — foi por isso que o MedirSolaReal da V4 não pegou): para cada SkinnedMeshRenderer do avatar, a posição do osso LeftFoot na ligação
(bindpose⁻¹) menos o vértice mais baixo dos vértices do pé (osso dominante LeftFoot/LeftToe*), × a escala do renderer; fica a MAIOR (o calçado).
Só sobe a sola (nunca abaixo da anatômica) e só entre 3 e 20 cm. O dedo sobe a mesma diferença. Nada gira: só a altura do corpo muda (o ajuste
do PesNoChaoNpc sobe o quadril), então o tornozelo não muda — conferido pela Biomecanica antes × depois no Play.
Uso: python -I aplicarSola.py [--copia DIR | --desfazer]   (no Assets exige as travas; quem chama confere play=False)"""
import os, sys, shutil, subprocess
REPO = r"D:/Pipa Verse/Pipa-Verse"; RAIZ = REPO + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = REPO + "/tools"
AQUI = os.path.dirname(os.path.abspath(__file__)); NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
TROCAS = [
 ("            solaPe = 0.11f * perna;" + NL + "            if (dedoE != null && dedoD != null) solaDedo = 0.035f * perna;" + NL + "            return true;" + NL,
  "            solaPe = 0.11f * perna;" + NL + "            if (dedoE != null && dedoD != null) solaDedo = 0.035f * perna;" + NL +
  "            SolaDoCalcado();   // 25/11/2026 (P04 SOLA): o calçado é mais fundo que o pé descalço (0,11 × perna)" + NL + "            return true;" + NL),
 ("        bool Calibrar()" + NL,
  "        /// <summary>25/11/2026 (P04 SOLA): sola medida na MALHA do calçado, na pose de ligação (em pé, pés no chão — vale em qualquer pose):" + NL +
  "        /// osso LeftFoot na ligação menos o vértice mais baixo do pé (osso dominante LeftFoot/LeftToe*), × escala do renderer; fica a maior entre as" + NL +
  "        /// peças (o calçado). Só sobe a sola (nunca abaixo da anatômica), entre 3 e 20 cm; o dedo sobe a mesma diferença. Medido nos despejos:" + NL +
  "        /// pé descalço 63 mm = 0,11 × perna; calçado 79 mm (+16) e 101 mm (+34) — os −15…−33 mm dos censos.</summary>" + NL +
  "        [System.NonSerialized] public float SolaCalcado = -1f;" + NL +
  "        void SolaDoCalcado()" + NL +
  "        {" + NL +
  "            if (anim == null || solaPe < 0f) return;" + NL +
  "            float maior = -1f;" + NL +
  "            foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(true))" + NL +
  "            {" + NL +
  "                var m = r.sharedMesh; if (m == null || !m.isReadable) continue;" + NL +
  "                var bs = r.bones; var bp = m.bindposes; if (bs == null || bp == null || bs.Length != bp.Length) continue;" + NL +
  "                BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { } if (bw == null || bw.Length != m.vertexCount) continue;" + NL +
  "                int iPe = -1; var ehPe = new bool[bs.Length];" + NL +
  "                for (int i = 0; i < bs.Length; i++)" + NL +
  "                {" + NL +
  "                    if (bs[i] == null) continue; var n = bs[i].name.EndsWith(\"Bind\") ? bs[i].name.Substring(0, bs[i].name.Length - 4) : bs[i].name;" + NL +
  "                    if (n == \"LeftFoot\") iPe = i;" + NL +
  "                    ehPe[i] = n == \"LeftFoot\" || n.StartsWith(\"LeftToe\");" + NL +
  "                }" + NL +
  "                if (iPe < 0) continue;" + NL +
  "                float ossoY = bp[iPe].inverse.GetColumn(3).y, menor = float.PositiveInfinity; var vs = m.vertices;" + NL +
  "                for (int i = 0; i < vs.Length; i++) if (bw[i].boneIndex0 < ehPe.Length && ehPe[bw[i].boneIndex0] && vs[i].y < menor) menor = vs[i].y;" + NL +
  "                if (float.IsInfinity(menor)) continue;" + NL +
  "                float prof = (ossoY - menor) * Mathf.Abs(r.transform.lossyScale.y);" + NL +
  "                if (prof > maior) maior = prof;" + NL +
  "            }" + NL +
  "            SolaCalcado = maior;" + NL +
  "            if (maior < 0.03f || maior > 0.20f || maior <= solaPe) return;" + NL +
  "            float d = maior - solaPe; solaPe = maior; if (solaDedo >= 0f) solaDedo += d;" + NL +
  "        }" + NL + NL +
  "        bool Calibrar()" + NL),
]
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    travas = os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")
    if "--desfazer" in sys.argv:   # reverte SÓ os trechos deste patch (o outro patch no mesmo arquivo fica)
        if not copia and not travas: print("FALHA: exige as travas"); return 1
        alvo = os.path.join(copia or RAIZ, REL); raw = open(alvo, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
        for a, b in reversed(TROCAS):
            if t.count(b) != 1: print(f"FALHA ao desfazer: trecho {t.count(b)}x: {b[:60]!r}"); return 1
            t = t.replace(b, a)
        open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("desfeito (só este patch):", REL); return 0
    if not copia and not travas: print("FALHA: exige as travas"); return 1
    src = os.path.join(copia, REL) if copia and os.path.exists(os.path.join(copia, REL)) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 SOLA" in t: print("já aplicado"); return 0
    for a, b in TROCAS:
        n = t.count(a)
        if n != 1: print(f"FALHA: trecho {n}x: {a[:80]!r}"); return 1
        t = t.replace(a, b)
    if not copia: os.makedirs(os.path.join(AQUI, "antes"), exist_ok=True); shutil.copyfile(os.path.join(RAIZ, REL), os.path.join(AQUI, "antes", "PesNoChaoNpc.cs"))
    p = os.path.join(copia or RAIZ, REL); os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", p); return 0
if __name__ == "__main__": sys.exit(main())

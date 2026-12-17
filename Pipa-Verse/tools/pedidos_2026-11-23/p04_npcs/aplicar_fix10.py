# -*- coding: utf-8 -*-
"""P04 FIX10 (25/11 17:45): SOLA PELA MALHA (LEI: pé × chão ≤ 1 mm dentro). A altura vinha da estimativa pelos ossos (sola medida na ligação);
Digo −8 mm, Arthur −2 mm. Agora, em pé, a cada 0,4 s (perto e na tela) o calçado REAL é assado (vértices presos a Foot/Toe), o vértice mais baixo
é comparado com o chão sob ele e o resíduo vai para correcaoMalha (−3…+5 cm), somada na altura todo quadro. Alvo +0,5 mm.
Uso: python -I aplicar_fix10.py [--copia DIR]"""
import os, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts"; TOOLS = r"D:/Pipa Verse/Pipa-Verse/tools"; NL = chr(10); REL = "Avatar/PesNoChaoNpc.cs"
A = "            quadril.position += Vector3.up * ajuste;" + NL
B = NL.join([
 "            quadril.position += Vector3.up * (ajuste + correcaoMalha);   // P04 FIX10: + resíduo medido na malha do calçado",
 "            if (Time.time >= proxMalha) MedirSolaNaMalha();",
 ""])
C = "        float ChaoSemMovel(Vector3 p)" + NL
D = NL.join([
 "        // ---- 25/11/2026 (P04 FIX10): sola medida na MALHA do calçado contra o chão real (LEI ≤ 1 mm dentro)",
 "        [System.NonSerialized] public float correcaoMalha;",
 "        float proxMalha; Mesh malhaSola; System.Collections.Generic.List<SkinnedMeshRenderer> smrPe; System.Collections.Generic.List<int[]> idxPe;",
 "        void MedirSolaNaMalha()",
 "        {",
 "            proxMalha = Time.time + 0.4f + Random.value * 0.1f;",
 "            var cam = Camera.main; if (cam == null || anim == null) return;",
 "            if ((anim.transform.position - cam.transform.position).sqrMagnitude > 30f * 30f) return;",
 "            if (smrPe == null)",
 "            {",
 "                smrPe = new System.Collections.Generic.List<SkinnedMeshRenderer>(); idxPe = new System.Collections.Generic.List<int[]>();",
 "                foreach (var r in anim.GetComponentsInChildren<SkinnedMeshRenderer>(false))",
 "                {",
 "                    var m = r.sharedMesh; if (m == null || !m.isReadable) continue; var bs = r.bones; BoneWeight[] bw = null; try { bw = m.boneWeights; } catch { }",
 "                    if (bs == null || bw == null || bw.Length != m.vertexCount) continue;",
 "                    var eh = new bool[bs.Length]; bool algum = false;",
 "                    for (int i = 0; i < bs.Length; i++) { if (bs[i] == null) continue; var n = bs[i].name; eh[i] = n.Contains(\"Foot\") || n.Contains(\"Toe\"); algum |= eh[i]; }",
 "                    if (!algum) continue; var l = new System.Collections.Generic.List<int>();",
 "                    for (int i = 0; i < bw.Length; i++) if (bw[i].boneIndex0 < eh.Length && eh[bw[i].boneIndex0]) l.Add(i);",
 "                    if (l.Count > 0) { smrPe.Add(r); idxPe.Add(l.ToArray()); }",
 "                }",
 "            }",
 "            if (smrPe.Count == 0) return; if (malhaSola == null) malhaSola = new Mesh();",
 "            float menor = float.PositiveInfinity; Vector3 baixo = default; bool visivel = false;",
 "            for (int k = 0; k < smrPe.Count; k++)",
 "            {",
 "                var r = smrPe[k]; if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; visivel |= r.isVisible;",
 "                r.BakeMesh(malhaSola, true); var M = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = malhaSola.vertices;",
 "                foreach (var i in idxPe[k]) { if (i >= vs.Length) continue; var w = M.MultiplyPoint3x4(vs[i]); if (w.y < menor) { menor = w.y; baixo = w; } }",
 "            }",
 "            if (!visivel || float.IsInfinity(menor)) return;",
 "            float ch = ChaoSemMovel(baixo); if (float.IsNaN(ch)) return;",
 "            float res = menor - ch;   // > 0 no ar, < 0 dentro do chão",
 "            if (Mathf.Abs(res) > 0.10f) return;   // escada/degrau/pulo: não é a sola",
 "            correcaoMalha = Mathf.Clamp(correcaoMalha - (res - 0.0005f), -0.03f, 0.05f);",
 "        }",
 "",
 "        float ChaoSemMovel(Vector3 p)",
 ""])
def main():
    copia = sys.argv[sys.argv.index("--copia") + 1] if "--copia" in sys.argv else None
    if not copia and not (os.path.isdir(TOOLS + "/.trava_unity") and os.path.isdir(TOOLS + "/.trava_codigo")): print("FALHA: exige as travas"); return 1
    alvo = os.path.join(copia or RAIZ, REL); src = alvo if os.path.exists(alvo) else os.path.join(RAIZ, REL)
    raw = open(src, "rb").read(); bom = raw[:3] == b"\xef\xbb\xbf"; t = raw.decode("utf-8-sig"); crlf = "\r\n" in t; t = t.replace("\r\n", NL)
    if "P04 FIX10" in t: print("ja aplicado"); return 0
    for a, b in ((A, B), (C, D)):
        if t.count(a) != 1: print("FALHA ancora", t.count(a), a[:60]); return 1
        t = t.replace(a, b)
    os.makedirs(os.path.dirname(alvo), exist_ok=True)
    open(alvo, "w", encoding="utf-8-sig" if bom else "utf-8", newline="").write(t.replace(NL, "\r\n") if crlf else t); print("gravado", REL); return 0
if __name__ == "__main__": sys.exit(main())

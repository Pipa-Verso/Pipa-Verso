p = r"D:\Pipa Verse\Pipa-Verse\tools\agentes_29-10\gari\novo\VarredorPraca.cs"
s = open(p, encoding="utf-8").read()

def troca(a, b):
    global s
    assert s.count(a) == 1, a[:80]
    s = s.replace(a, b)

troca("struct Furo { public bool ok, tentou; public Vector3 local; public float raio; }",
      "struct Furo { public bool ok, tentou; public Vector3 local; public float raio; public float[] dedo; }")

troca("""            var pts = new List<Vector2>();
            var malha = new Mesh();""",
"""            var pts = new List<Vector2>(); var palma = new List<Vector2>();
            // grossura de cada dedo (polegar, indicador, médio, anelar, mínimo): distância mediana da pele à 1ª falange
            string[] nomes = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
            var raios = new List<float>[5]; for (int k = 0; k < 5; k++) raios[k] = new List<float>();
            var ossosDedo = lado == "Left" ? DedosE : DedosD;
            var malha = new Mesh();""")

troca("""                    var d = m.MultiplyPoint3x4(vs[i]) - cerdas; float t = Vector3.Dot(d, eixo);
                    if (Mathf.Abs(t - tc) > 0.035f) continue;
                    pts.Add(new Vector2(Vector3.Dot(d, e1), Vector3.Dot(d, e2)));""",
"""                    var pw = m.MultiplyPoint3x4(vs[i]);
                    var d = pw - cerdas; float t = Vector3.Dot(d, eixo);
                    // osso dominante do vértice
                    int bi = w.boneIndex0; float wm = w.weight0;
                    if (w.weight1 > wm) { bi = w.boneIndex1; wm = w.weight1; } if (w.weight2 > wm) { bi = w.boneIndex2; wm = w.weight2; } if (w.weight3 > wm) { bi = w.boneIndex3; }
                    var dono = bi >= 0 && bi < ossos.Length && ossos[bi] != null ? ossos[bi].name.Replace("Bind", "") : "";
                    for (int k = 0; k < 5; k++)
                        if (dono == lado + "Hand" + nomes[k] + "1")
                        {
                            var a0 = anim.GetBoneTransform(ossosDedo[k, 0]); var a1 = anim.GetBoneTransform(ossosDedo[k, 1]);
                            if (a0 != null && a1 != null)
                            {
                                var sg = a1.position - a0.position; float u = Mathf.Clamp01(Vector3.Dot(pw - a0.position, sg) / Mathf.Max(1e-8f, sg.sqrMagnitude));
                                raios[k].Add((pw - (a0.position + sg * u)).magnitude);
                            }
                        }
                    if (Mathf.Abs(t - tc) > 0.035f) continue;
                    var q2 = new Vector2(Vector3.Dot(d, e1), Vector3.Dot(d, e2));
                    pts.Add(q2);
                    if (dono == lado + "Hand") palma.Add(q2);""")

troca("""            if (melhor <= 0f) { Debug.LogWarning($"VarredorPraca: furo do punho {lado} não achado"); return; }
            var mundo = cerdas + eixo * tc + e1 * centro.x + e2 * centro.y;
            f.local = mao.InverseTransformPoint(mundo); f.raio = melhor; f.ok = true;
            Debug.Log($"VarredorPraca: furo do punho {lado}: raio {melhor * 1000f:F1} mm, a {centro.magnitude * 1000f:F1} mm do eixo do Blender ({pts.Count} vértices)");""",
"""            if (melhor <= 0f) { Debug.LogWarning($"VarredorPraca: furo do punho {lado} não achado"); return; }
            // o cabo encosta na palma (1 mm de folga) e se afasta dela o necessário: quem abre são os dedos (Envolver)
            float R = RaioCabo, dp = float.MaxValue; var pp = centro;
            foreach (var p in palma) { float dd = (p - centro).magnitude; if (dd < dp) { dp = dd; pp = p; } }
            var centroFuro = centro;
            if (dp < R + 0.001f && dp > 1e-5f) centro += (centro - pp).normalized * (R + 0.001f - dp);
            var mundo = cerdas + eixo * tc + e1 * centro.x + e2 * centro.y;
            f.local = mao.InverseTransformPoint(mundo); f.raio = melhor; f.ok = true;
            f.dedo = new float[5];
            for (int k = 0; k < 5; k++) { if (raios[k].Count == 0) continue; raios[k].Sort(); f.dedo[k] = raios[k][raios[k].Count / 2]; }
            Debug.Log($"VarredorPraca: punho {lado}: furo raio {melhor * 1000f:F1} mm a {centroFuro.magnitude * 1000f:F1} mm do eixo do Blender; palma a {dp * 1000f:F1} mm → cabo (raio {R * 1000f:F1} mm) afastado {(centro - centroFuro).magnitude * 1000f:F1} mm; dedos {string.Join("/", System.Array.ConvertAll(f.dedo, x => (x * 1000f).ToString("F1")))} mm");""")

troca("float rf = f.dedo[d] > 0f ? f.dedo[d] : 0.008f * escala;",
      "float rf = f.dedo != null && f.dedo[d] > 0f ? f.dedo[d] : 0.008f * escala;")
open(p, "w", encoding="utf-8").write(s)
print("ok")

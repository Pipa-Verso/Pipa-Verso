// Pedido 11/12 item 6 (CQ: "pé do muro de arrimo serrilhado ao lado da calçada"). Causa: a saia T35_Base_Cerca (13/11, t35_base4) foi
// gerada em grade de 25 cm seguindo o contorno medido da calçada: a frente dela, na frente do muro novo da laje (Laje_Principal_Base),
// é um zigue-zague (z 368,75–370,1, normais facetadas); visto da rua o pé fica serrilhado.
// Gerador: na faixa do muro (x −90,6…−57,1, até a escada) a frente passa a ser RETA: o contorno convexo de baixo (lado da rua) de tudo o
// que tem de ficar apoiado (pé da balaustrada Guarda_corpos e a saia antiga) — poucos trechos retos, nunca atrás da balaustrada. Da frente
// até a face do muro: bloco de 12,20 (abaixo do Patamar_Alto, 12,25, e da calçada, 12,40–12,45: o pé é a reta onde a face corta a calçada) a 15,25 (topo da laje),
// com os materiais da laje (topo = submalha 0, lado = 1) e UV em metros como a laje. Da saia antiga sai o que fica na frente do muro e abaixo
// de 15,255 (a mureta de 15,25–15,50 sob a balaustrada fica). Objeto Bairro_LajeNova/T35_Base_Cerca_frente + MeshCollider.
// ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const float X0 = -90.6f, X1 = -57.1f, YB = 12.20f, YT = 15.25f;   // pé 5 cm abaixo do Patamar_Alto (12,25) e 20 cm abaixo da calçada
  static List<Vector3[]> Faces(GameObject g) { var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var l = new List<Vector3[]>();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var a = v[t[i]]; var b = v[t[i+1]]; var c = v[t[i+2]]; var n = Vector3.Cross(b - a, c - a).normalized; if (Mathf.Abs(n.y) < 0.3f && n.z < -0.5f) l.Add(new[]{a,b,c}); } } return l; }
  // face do muro: menor z das faces voltadas para a rua cortadas pela vertical x
  static float Muro(List<Vector3[]> F, float x) { float z = 999f; foreach (var t in F) for (int e = 0; e < 3; e++) { var a = t[e]; var b = t[(e + 1) % 3]; if ((a.x - x) * (b.x - x) > 0f || Mathf.Abs(a.x - b.x) < 1e-5f) continue; float u = (x - a.x) / (b.x - a.x); z = Mathf.Min(z, a.z + u * (b.z - a.z)); } return z; }
  public static string Run() {
    var B = GameObject.Find("ReeloCityBairros/Bairro_LajeNova"); var laje = B.transform.Find("Laje_Principal_Base").gameObject; var saia = B.transform.Find("T35_Base_Cerca").gameObject;
    var gc = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).First(r => r.name == "Guarda_corpos");
    var F = Faces(laje); var sb = new StringBuilder();
    // pontos que têm de ficar sobre o bloco: pé da balaustrada (−3 cm) e a saia antiga na frente do muro
    var pts = new List<Vector2>();
    { var W = gc.transform.localToWorldMatrix; foreach (var p0 in gc.GetComponent<MeshFilter>().sharedMesh.vertices) { var p = W.MultiplyPoint3x4(p0); if (p.x < X0 || p.x > X1 || p.z < 367f || p.z > 373f || p.y < 15.2f || p.y > 16.6f) continue; if (p.z < Muro(F, p.x)) pts.Add(new Vector2(p.x, p.z - 0.03f)); } }
    var sm = saia.GetComponent<MeshFilter>().sharedMesh; var SW = saia.transform.localToWorldMatrix; var sv = sm.vertices.Select(p => SW.MultiplyPoint3x4(p)).ToArray();
    foreach (var p in sv) if (p.x >= X0 && p.x <= X1 && p.z < Muro(F, p.x) && p.y < 15.6f) pts.Add(new Vector2(p.x, p.z));
    // contorno convexo de baixo (menor z) — cadeia de Andrew
    pts = pts.OrderBy(p => p.x).ThenBy(p => p.y).ToList(); var H = new List<Vector2>();
    foreach (var p in pts) { while (H.Count >= 2 && ((H[H.Count - 1].x - H[H.Count - 2].x) * (p.y - H[H.Count - 2].y) - (H[H.Count - 1].y - H[H.Count - 2].y) * (p.x - H[H.Count - 2].x)) <= 0f) H.RemoveAt(H.Count - 1); H.Add(p); }
    // simplifica: tira vértices quase alinhados (< 2 cm)
    for (int i = 1; i < H.Count - 1;) { var a = H[i - 1]; var c = H[i + 1]; float u = (H[i].x - a.x) / Mathf.Max(1e-4f, c.x - a.x); if (Mathf.Abs(a.y + u * (c.y - a.y) - H[i].y) < 0.02f) H.RemoveAt(i); else i++; }
    sb.Append($"pontos {pts.Count}; frente reta com {H.Count - 1} trechos: " + string.Join(" ", H.Select(h => $"({h.x:F2};{h.y:F2})")) + "\n");
    float Frente(float x) { for (int i = 0; i < H.Count - 1; i++) if (x >= H[i].x - 1e-4f && x <= H[i + 1].x + 1e-4f) { float u = (x - H[i].x) / Mathf.Max(1e-4f, H[i + 1].x - H[i].x); return H[i].y + u * (H[i + 1].y - H[i].y); } return 999f; }
    // xs: vértices da frente + quebras do muro (a cada 0,1 m para pegar as quebras e a ponta)
    var xs = new SortedSet<float>(H.Select(h => h.x)); for (float x = Mathf.Ceil(H[0].x * 10) / 10; x < H[H.Count - 1].x; x += 0.1f) xs.Add(x);
    var X = xs.Where(x => Muro(F, x) - Frente(x) > 0.001f).ToList();
    float fund = 999f, raso = 0f; foreach (var x in X) { float d = Muro(F, x) - Frente(x); fund = Mathf.Min(fund, d); raso = Mathf.Max(raso, d); }
    sb.Append($"bloco de x {X.First():F2} a {X.Last():F2}; profundidade da frente ao muro {fund:F2}–{raso:F2} m\n");
    // o que a frente toca no chão: raio a 5 cm na frente dela
    var chao = new Dictionary<string, int>(); int fora = 0;
    foreach (var x in X) { var o = new Vector3(x, 20f, Frente(x) - 0.05f); foreach (var h in Physics.RaycastAll(o, Vector3.down, 30f).OrderBy(h => h.distance)) { if (h.collider.name.StartsWith("T35") || h.collider.name.StartsWith("Laje")) continue; string k = h.collider.name + (h.point.y < 12.3f ? "(baixo)" : ""); chao[k] = chao.TryGetValue(k, out var n) ? n + 1 : 1; if (h.point.y < 12.3f || h.point.y > 12.6f) fora++; break; } }
    sb.Append("chão na frente da face: " + string.Join(", ", chao.Select(kv => $"{kv.Key}×{kv.Value}")) + $"; fora da calçada {fora}\n");
    // tirar da saia antiga: frente do muro e abaixo de 15,255
    int tira = 0; var novos = new List<int>[sm.subMeshCount];
    for (int s = 0; s < sm.subMeshCount; s++) { novos[s] = new List<int>(); var t = sm.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var c = (sv[t[i]] + sv[t[i+1]] + sv[t[i+2]]) / 3f; if (c.x >= X0 && c.x <= X1 && c.z < Muro(F, c.x) + 0.02f && c.y <= 15.255f) { tira++; continue; } novos[s].Add(t[i]); novos[s].Add(t[i+1]); novos[s].Add(t[i+2]); } }
    sb.Append($"saia antiga: {tira} triângulos saem (frente do muro, abaixo de 15,255)\n");
    if ("@ARG@" != "APLICAR") return sb.ToString();
    // UV da laje: metros × escala lida no topo da laje
    var lm = laje.GetComponent<MeshFilter>().sharedMesh; var lv = lm.vertices; var luv = lm.uv; float esc = 0.25f; { var LW = laje.transform.localToWorldMatrix; var t0 = lm.GetTriangles(0); var a = LW.MultiplyPoint3x4(lv[t0[0]]); var b = LW.MultiplyPoint3x4(lv[t0[1]]); float dw = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)); float du = Vector2.Distance(luv[t0[0]], luv[t0[1]]); if (dw > 0.1f && du > 1e-4f) esc = du / dw; }
    var V = new List<Vector3>(); var U = new List<Vector2>(); var T0 = new List<int>(); var T1 = new List<int>();
    void Q(List<int> T, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) { int i = V.Count; V.AddRange(new[]{ a, b, c, d }); U.AddRange(new[]{ ua, ub, uc, ud }); T.AddRange(new[]{ i, i + 1, i + 2, i, i + 2, i + 3 }); }
    float s0 = 0f;
    for (int i = 0; i < X.Count - 1; i++) { float xa = X[i], xb = X[i + 1]; var fa = new Vector3(xa, YT, Frente(xa)); var fb = new Vector3(xb, YT, Frente(xb)); var ma = new Vector3(xa, YT, Muro(F, xa)); var mb = new Vector3(xb, YT, Muro(F, xb));
      Q(T0, fa, ma, mb, fb, new Vector2(fa.x, fa.z) * esc, new Vector2(ma.x, ma.z) * esc, new Vector2(mb.x, mb.z) * esc, new Vector2(fb.x, fb.z) * esc);   // topo (normal para cima)
      float len = Vector2.Distance(new Vector2(fa.x, fa.z), new Vector2(fb.x, fb.z)); var ba = new Vector3(xa, YB, fa.z); var bb = new Vector3(xb, YB, fb.z);
      Q(T1, ba, fa, fb, bb, new Vector2(s0, YB) * esc, new Vector2(s0, YT) * esc, new Vector2(s0 + len, YT) * esc, new Vector2(s0 + len, YB) * esc); s0 += len; }   // frente (normal para a rua)
    { float x = X[0]; var f = Frente(x); var m = Muro(F, x); Q(T1, new Vector3(x, YB, m), new Vector3(x, YT, m), new Vector3(x, YT, f), new Vector3(x, YB, f), new Vector2(m, YB) * esc, new Vector2(m, YT) * esc, new Vector2(f, YT) * esc, new Vector2(f, YB) * esc); }
    { float x = X[X.Count - 1]; var f = Frente(x); var m = Muro(F, x); Q(T1, new Vector3(x, YB, f), new Vector3(x, YT, f), new Vector3(x, YT, m), new Vector3(x, YB, m), new Vector2(f, YB) * esc, new Vector2(f, YT) * esc, new Vector2(m, YT) * esc, new Vector2(m, YB) * esc); }
    var mesh = new Mesh { name = "T35_Base_Cerca_frente_2026-12-11" }; mesh.SetVertices(V); mesh.SetUVs(0, U); mesh.subMeshCount = 2; mesh.SetTriangles(T0, 0); mesh.SetTriangles(T1, 1); mesh.RecalculateNormals(); mesh.RecalculateBounds(); mesh.RecalculateTangents();
    // conferir sentido das normais (topo para cima, frente para a rua)
    var nn = mesh.normals; if (nn[0].y < 0.9f || nn[6].z > -0.3f) { sb.Append($"normais erradas topo={nn[0]} frente={nn[6]}: não aplicado"); return sb.ToString(); }
    const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T35/T35_Base_Cerca_frente_2026-12-11.asset"; AssetDatabase.DeleteAsset(A); AssetDatabase.CreateAsset(mesh, A);
    // saia antiga sem a frente (mesmo asset, mesmos vértices)
    var nova = Object.Instantiate(sm); nova.name = sm.name; for (int s = 0; s < sm.subMeshCount; s++) nova.SetTriangles(novos[s], s); nova.RecalculateBounds();
    string SA = AssetDatabase.GetAssetPath(sm); EditorUtility.CopySerialized(nova, sm); EditorUtility.SetDirty(sm); AssetDatabase.SaveAssets();
    var mc = saia.GetComponent<MeshCollider>(); if (mc) { mc.sharedMesh = null; mc.sharedMesh = sm; }
    var velho = B.transform.Find("T35_Base_Cerca_frente"); if (velho) Object.DestroyImmediate(velho.gameObject);
    var g = new GameObject("T35_Base_Cerca_frente"); g.transform.SetParent(B.transform, false); g.transform.position = Vector3.zero; g.transform.rotation = Quaternion.identity; g.layer = laje.layer; GameObjectUtility.SetStaticEditorFlags(g, GameObjectUtility.GetStaticEditorFlags(laje));
    var mm = AssetDatabase.LoadAssetAtPath<Mesh>(A); g.AddComponent<MeshFilter>().sharedMesh = mm; { var lm2 = laje.GetComponent<Renderer>().sharedMaterials; g.AddComponent<MeshRenderer>().sharedMaterials = new[]{ lm2[1], lm2[1] }; }   // topo = capa do muro: material do muro (cen_item6_mat) g.AddComponent<MeshCollider>().sharedMesh = mm;
    EditorSceneManager.MarkSceneDirty(B.scene); sb.Append($"APLICADO: {V.Count} vértices, UV {esc:F3}/m, saia antiga {SA} regravada"); return sb.ToString(); } }

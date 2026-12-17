// Pedido 11/12 item 15: o lago do Parque está sem água. ARG = ANALISAR | APLICAR
// Causa: a bacia é só a parede Terreno_borda_lago (anel vertical de 0 a −1 m); a grama da cidade (Chao_grama_cidade, −0,08) passa por
// cima de tudo, então dentro do contorno aparece grama e não existe fundo nem água.
// Correção: (1) recorta a grama DENTRO do contorno da parede (triângulos que tocam o interior são subdivididos até ≤0,5 m e só os de fora
// ficam; a beirada fica escondida sob o Passeio_lago), malha visual = malha de colisão; (2) fundo do lago a −1 m (mesmo material da parede,
// com colisor = malha visual); (3) água "Lago_agua" (material AguaLago, o mesmo do lago grande; o nome faz o AguaMundo/natação enxergar)
// a −0,15 m, em anéis concêntricos do contorno (malha densa para as ondas do shader).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  const float NIVEL = -0.15f, FUNDO = -1.0f;
  static List<Vector2> poli; static Vector2 pmin, pmax;
  static bool Dentro(Vector2 p) { if (p.x < pmin.x || p.y < pmin.y || p.x > pmax.x || p.y > pmax.y) return false; bool d = false; for (int i = 0, j = poli.Count - 1; i < poli.Count; j = i++) { var a = poli[i]; var b = poli[j]; if (((a.y > p.y) != (b.y > p.y)) && (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)) d = !d; } return d; }
  static Vector2 XZ(Vector3 v) => new Vector2(v.x, v.z);
  // vértice com atributos
  struct V { public Vector3 p, n; public Vector2 uv, uv2; public Color c; public Vector4 t; }
  static V Mix(V a, V b) => new V { p = (a.p + b.p) * 0.5f, n = (a.n + b.n).normalized, uv = (a.uv + b.uv) * 0.5f, uv2 = (a.uv2 + b.uv2) * 0.5f, c = (a.c + b.c) * 0.5f, t = (a.t + b.t) * 0.5f };
  static List<V> outV; static List<int> outT; static Matrix4x4 W;
  static int Add(V v) { outV.Add(v); return outV.Count - 1; }
  static bool ToqueDentro(V a, V b, V c) {
    Vector2 A = XZ(W.MultiplyPoint3x4(a.p)), B = XZ(W.MultiplyPoint3x4(b.p)), C = XZ(W.MultiplyPoint3x4(c.p));
    foreach (var q in new[] { A, B, C, (A + B + C) / 3f, (A + B) / 2f, (B + C) / 2f, (C + A) / 2f, (A + (A + B + C) / 3f) / 2f, (B + (A + B + C) / 3f) / 2f, (C + (A + B + C) / 3f) / 2f }) if (Dentro(q)) return true;
    // aresta do contorno cruzando o triângulo
    foreach (var p in poli) if (PontoNoTri(p, A, B, C)) return true;
    return false; }
  static bool PontoNoTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float d1 = S(p, a, b), d2 = S(p, b, c), d3 = S(p, c, a); bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos); }
  static float S(Vector2 p1, Vector2 p2, Vector2 p3) => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
  static int cortados, removidos;
  static void Tri(V a, V b, V c, int prof) {
    Vector2 A = XZ(W.MultiplyPoint3x4(a.p)), B = XZ(W.MultiplyPoint3x4(b.p)), C = XZ(W.MultiplyPoint3x4(c.p));
    var mn = Vector2.Min(A, Vector2.Min(B, C)); var mx = Vector2.Max(A, Vector2.Max(B, C));
    if (mx.x < pmin.x - 0.01f || mx.y < pmin.y - 0.01f || mn.x > pmax.x + 0.01f || mn.y > pmax.y + 0.01f || !ToqueDentro(a, b, c)) { outT.Add(Add(a)); outT.Add(Add(b)); outT.Add(Add(c)); return; }
    float lado = Mathf.Max((A - B).magnitude, Mathf.Max((B - C).magnitude, (C - A).magnitude));
    if (lado <= 0.5f || prof > 8) { removidos++; return; }
    cortados++; var ab = Mix(a, b); var bc = Mix(b, c); var ca = Mix(c, a);
    Tri(a, ab, ca, prof + 1); Tri(ab, b, bc, prof + 1); Tri(ca, bc, c, prof + 1); Tri(ab, bc, ca, prof + 1); }
  public static string Run() {
    bool aplicar = "@ARG@" == "APLICAR"; var sb = new StringBuilder();
    var borda = GameObject.Find("ReeloCityBairros/Bairro_Parque/Terreno_borda_lago"); var grama = GameObject.Find("ReeloCityBairros/Chao_grama_cidade");
    var parque = GameObject.Find("ReeloCityBairros/Bairro_Parque"); var lagoGrande = GameObject.Find("ReeloCityBairros/Lago_agua");
    if (!borda || !grama || !parque || !lagoGrande) return "faltou objeto";
    if (parque.transform.Find("Lago_agua") != null) return "já tem Lago_agua no Bairro_Parque";
    var bm = borda.GetComponent<MeshFilter>().sharedMesh; var bv = bm.vertices.Select(v => borda.transform.TransformPoint(v)).ToList();
    var topo = bv.Where(v => v.y > -0.5f).ToList(); var cen = new Vector2(topo.Average(v => v.x), topo.Average(v => v.z));
    var ord = topo.Select(v => XZ(v)).OrderBy(p => Mathf.Atan2(p.y - cen.y, p.x - cen.x)).ToList();
    poli = new List<Vector2>(); foreach (var p in ord) if (poli.Count == 0 || (poli[poli.Count - 1] - p).sqrMagnitude > 1e-4f) poli.Add(p);
    if ((poli[0] - poli[poli.Count - 1]).sqrMagnitude < 1e-4f) poli.RemoveAt(poli.Count - 1);
    pmin = new Vector2(poli.Min(p => p.x), poli.Min(p => p.y)); pmax = new Vector2(poli.Max(p => p.x), poli.Max(p => p.y));
    // estrela a partir do centro? (cada raio cruza o contorno uma vez)
    bool estrela = true; for (int i = 0; i < 72 && estrela; i++) { float a = i * Mathf.PI / 36f; int cruz = 0; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); for (float r = 0.25f; r < 60f; r += 0.25f) { bool den = Dentro(cen + d * r), den2 = Dentro(cen + d * (r + 0.25f)); if (den != den2) cruz++; } if (cruz != 1) estrela = false; }
    float area = 0; for (int i = 0, j = poli.Count - 1; i < poli.Count; j = i++) area += (poli[j].x * poli[i].y - poli[i].x * poli[j].y) * 0.5f;
    sb.Append($"contorno: {poli.Count} pontos, centro ({cen.x:F1},{cen.y:F1}), {pmax.x - pmin.x:F1} x {pmax.y - pmin.y:F1} m, área {Mathf.Abs(area):F0} m², estrela={estrela}; ");
    // grama
    var gm = grama.GetComponent<MeshFilter>().sharedMesh; W = grama.transform.localToWorldMatrix;
    var gv = gm.vertices; var gn = gm.normals; var guv = gm.uv; var guv2 = gm.uv2; var gc = gm.colors; var gt = gm.tangents; var tris = gm.triangles;
    bool tn = gn.Length == gv.Length, tuv = guv.Length == gv.Length, tuv2 = guv2.Length == gv.Length, tc = gc.Length == gv.Length, tt = gt.Length == gv.Length;
    outV = new List<V>(gv.Length + 1000); outT = new List<int>(tris.Length); cortados = 0; removidos = 0;
    // mantém os vértices originais na mesma ordem (índices iguais) e acrescenta os novos
    for (int i = 0; i < gv.Length; i++) outV.Add(new V { p = gv[i], n = tn ? gn[i] : Vector3.up, uv = tuv ? guv[i] : Vector2.zero, uv2 = tuv2 ? guv2[i] : Vector2.zero, c = tc ? gc[i] : Color.white, t = tt ? gt[i] : Vector4.zero });
    int mexidos = 0;
    for (int i = 0; i < tris.Length; i += 3) {
      Vector2 A = XZ(W.MultiplyPoint3x4(gv[tris[i]])), B = XZ(W.MultiplyPoint3x4(gv[tris[i + 1]])), C = XZ(W.MultiplyPoint3x4(gv[tris[i + 2]]));
      var mn = Vector2.Min(A, Vector2.Min(B, C)); var mx = Vector2.Max(A, Vector2.Max(B, C));
      if (mx.x < pmin.x - 0.01f || mx.y < pmin.y - 0.01f || mn.x > pmax.x + 0.01f || mn.y > pmax.y + 0.01f) { outT.Add(tris[i]); outT.Add(tris[i + 1]); outT.Add(tris[i + 2]); continue; }
      mexidos++; Tri(outV[tris[i]], outV[tris[i + 1]], outV[tris[i + 2]], 0); }
    sb.Append($"grama: {tris.Length / 3} tris, {mexidos} perto do lago, subdivisões {cortados}, pedaços tirados {removidos}, tris novos {outT.Count / 3}; ");
    if (!aplicar) return sb.ToString();
    string pasta = "Assets/PipaVerse/Cenario/ReeloCity/Malhas"; string arq = pasta + "/LagoParque_2026-12-11.asset";
    var nova = new Mesh { name = "Chao_grama_cidade_lago_parque", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
    nova.SetVertices(outV.Select(v => v.p).ToList()); if (tn) nova.SetNormals(outV.Select(v => v.n).ToList()); if (tuv) nova.SetUVs(0, outV.Select(v => v.uv).ToList()); if (tuv2) nova.SetUVs(1, outV.Select(v => v.uv2).ToList()); if (tc) nova.SetColors(outV.Select(v => v.c).ToList()); if (tt) nova.SetTangents(outV.Select(v => v.t).ToList());
    nova.SetTriangles(outT, 0); nova.RecalculateBounds();
    // fundo: leque do contorno a −1 m
    var fundo = new Mesh { name = "Lago_parque_fundo" }; var fv = new List<Vector3> { new Vector3(cen.x, FUNDO, cen.y) }; var fuv = new List<Vector2> { new Vector2(cen.x, cen.y) / 4f };
    foreach (var p in poli) { fv.Add(new Vector3(p.x, FUNDO, p.y)); fuv.Add(p / 4f); }
    var ft = new List<int>(); for (int i = 0; i < poli.Count; i++) { int a = 1 + i, b = 1 + (i + 1) % poli.Count; ft.AddRange(new[] { 0, b, a }); }
    fundo.SetVertices(fv); fundo.SetUVs(0, fuv); fundo.SetTriangles(ft, 0); fundo.RecalculateNormals();
    if (fundo.normals[0].y < 0) { for (int i = 0; i < ft.Count; i += 3) { int x = ft[i + 1]; ft[i + 1] = ft[i + 2]; ft[i + 2] = x; } fundo.SetTriangles(ft, 0); fundo.RecalculateNormals(); }
    fundo.RecalculateBounds(); fundo.RecalculateTangents();
    // água: 12 anéis do contorno até o centro
    var agua = new Mesh { name = "Lago_parque_agua" }; var av = new List<Vector3>(); var at = new List<int>(); int N = poli.Count, R = 12;
    for (int k = 0; k <= R; k++) { float s = 1f - k / (float)R; foreach (var p in poli) { var q = cen + (p - cen) * s; av.Add(new Vector3(q.x, NIVEL, q.y)); } }
    for (int k = 0; k < R; k++) for (int i = 0; i < N; i++) { int a = k * N + i, b = k * N + (i + 1) % N, c = (k + 1) * N + i, d = (k + 1) * N + (i + 1) % N; at.AddRange(new[] { a, c, b, b, c, d }); }
    agua.SetVertices(av); agua.SetUVs(0, av.Select(v => new Vector2(v.x, v.z)).ToList()); agua.SetTriangles(at, 0); agua.RecalculateNormals();
    if (agua.normals[0].y < 0) { for (int i = 0; i < at.Count; i += 3) { int x = at[i + 1]; at[i + 1] = at[i + 2]; at[i + 2] = x; } agua.SetTriangles(at, 0); agua.RecalculateNormals(); }
    agua.RecalculateBounds(); agua.RecalculateTangents();
    AssetDatabase.CreateAsset(nova, arq); AssetDatabase.AddObjectToAsset(fundo, arq); AssetDatabase.AddObjectToAsset(agua, arq); AssetDatabase.SaveAssets();
    // grama: visual e colisão = a mesma malha nova
    Undo.RecordObject(grama.GetComponent<MeshFilter>(), "lago"); grama.GetComponent<MeshFilter>().sharedMesh = nova;
    var gcol = grama.GetComponent<MeshCollider>(); string colAntes = gcol ? (gcol.sharedMesh ? gcol.sharedMesh.name : "-") : "sem"; if (gcol) gcol.sharedMesh = nova;
    // fundo
    var gf = new GameObject("Lago_parque_fundo"); gf.transform.SetParent(parque.transform, false); gf.transform.position = Vector3.zero; gf.transform.rotation = Quaternion.identity; gf.transform.localScale = Vector3.one;
    gf.transform.SetParent(parque.transform, true);
    gf.AddComponent<MeshFilter>().sharedMesh = fundo; gf.AddComponent<MeshRenderer>().sharedMaterials = borda.GetComponent<Renderer>().sharedMaterials; gf.AddComponent<MeshCollider>().sharedMesh = fundo;
    gf.isStatic = true; gf.layer = borda.layer;
    // água
    var ga = new GameObject("Lago_agua"); ga.transform.SetParent(parque.transform, true); ga.transform.position = Vector3.zero; ga.transform.rotation = Quaternion.identity;
    ga.AddComponent<MeshFilter>().sharedMesh = agua; var ar = ga.AddComponent<MeshRenderer>(); var lr = lagoGrande.GetComponent<MeshRenderer>();
    ar.sharedMaterials = lr.sharedMaterials; ar.shadowCastingMode = lr.shadowCastingMode; ar.receiveShadows = lr.receiveShadows;
    GameObjectUtility.SetStaticEditorFlags(ga, GameObjectUtility.GetStaticEditorFlags(lagoGrande)); ga.layer = lagoGrande.layer;
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    sb.Append($"APLICADO: {arq} (grama nova {outV.Count} v, fundo {fv.Count} v, água {av.Count} v); colisor da grama antes = {colAntes}");
    return sb.ToString(); } }

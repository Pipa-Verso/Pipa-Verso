// t01 (12/11/2026, Eduardo: "A rampa ta bugada, tem uma abertura na malha nessa lateral ai, corrija isso."):
// as 2 laterais dos 2 quarter pipes (QP_Oeste z=+-5, QP_Leste z=+-4) NAO existem nas malhas SM_Concreto_PISTA_SkateReelo
// (LOD0/1/2) do FBX - 4 lacos de borda aberta por LOD (medido em t01_diag3.cs). A face lateral era um n-gono concavo
// (arco de 40 segmentos + chanfro) e caiu na importacao. Aqui: cria copias das 3 malhas com a lateral fechada
// (triangulacao por orelhas do proprio laco, plano, normal para fora, UV planar na mesma densidade do concreto liso,
// submalha 0 = MAT_Pista_ConcretoLiso, como no Blender) em Models/*_lateral.asset e troca MeshFilter/MeshCollider
// das 3 pistas na ReeloCity (abre aditiva se nao estiver aberta, salva, fecha). ARG: "seco" = so mede; "aplicar" = grava.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  const string MODO = "@ARG@";
  const string FBX = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx";
  const string PASTA = "Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/";
  const string CENA = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  static StringBuilder sb = new StringBuilder();

  static Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));

  /// <summary>Lacos de borda aberta da submalha (soldando posicoes a 1 mm), cada um como lista ordenada de posicoes.</summary>
  static List<List<Vector3>> Lacos(Mesh m, int sub) {
    var v = m.vertices; var key = new Dictionary<Vector3Int, int>(); var id = new int[v.Length]; var pos = new List<Vector3>();
    for (int i = 0; i < v.Length; i++) { var k = K(v[i]); if (!key.TryGetValue(k, out int q)) { q = key.Count; key[k] = q; pos.Add(v[i]); } id[i] = q; }
    var t = m.GetTriangles(sub); var cont = new Dictionary<(int, int), int>();
    for (int i = 0; i < t.Length; i += 3) for (int e = 0; e < 3; e++) { int a = id[t[i + e]], b = id[t[i + (e + 1) % 3]]; if (a == b) continue; var kk = a < b ? (a, b) : (b, a); cont[kk] = cont.TryGetValue(kk, out int c) ? c + 1 : 1; }
    var adj = new Dictionary<int, List<int>>();
    foreach (var kv in cont) if (kv.Value == 1) { var (a, b) = kv.Key; if (!adj.ContainsKey(a)) adj[a] = new List<int>(); if (!adj.ContainsKey(b)) adj[b] = new List<int>(); adj[a].Add(b); adj[b].Add(a); }
    var vis = new HashSet<int>(); var res = new List<List<Vector3>>();
    foreach (var s in adj.Keys) {
      if (vis.Contains(s)) continue;
      if (adj[s].Count != 2) { sb.AppendLine($"  AVISO vertice com grau {adj[s].Count} em {pos[s].ToString("F3")}"); vis.Add(s); continue; }
      var laco = new List<int> { s }; vis.Add(s); int ant = s, at = adj[s][0];
      while (at != s && !vis.Contains(at)) { laco.Add(at); vis.Add(at); var viz = adj[at]; if (viz.Count != 2) break; int prox = viz[0] == ant ? viz[1] : viz[0]; ant = at; at = prox; }
      res.Add(laco.Select(i => pos[i]).ToList());
    }
    return res;
  }

  static float Cruz(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
  /// <summary>Triangulacao por orelhas de poligono simples (concavo ok). Devolve trincas de indices.</summary>
  static bool forcou;
  static List<int> Orelhas(List<Vector2> p) {
    forcou = false;
    var idx = Enumerable.Range(0, p.Count).ToList(); var tri = new List<int>();
    float area = 0; for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; area += a.x * b.y - b.x * a.y; }
    if (area < 0) idx.Reverse();   // anti-horario
    int guarda = 0;
    while (idx.Count > 3 && guarda++ < 100000) {
      bool achou = false;
      for (int i = 0; i < idx.Count; i++) {
        int ia = idx[(i + idx.Count - 1) % idx.Count], ib = idx[i], ic = idx[(i + 1) % idx.Count];
        var a = p[ia]; var b = p[ib]; var c = p[ic];
        float cr = Cruz(a, b, c);
        if (cr <= 1e-9f) { if (Mathf.Abs(cr) <= 1e-9f) { idx.RemoveAt(i); achou = true; break; } continue; }   // colinear: tira o ponto
        bool dentro = false;
        foreach (var j in idx) { if (j == ia || j == ib || j == ic) continue; var q = p[j];
          if ((q - a).sqrMagnitude < 1e-10f || (q - b).sqrMagnitude < 1e-10f || (q - c).sqrMagnitude < 1e-10f) continue;   // ponto repetido
          if (Cruz(a, b, q) > 1e-10f && Cruz(b, c, q) > 1e-10f && Cruz(c, a, q) > 1e-10f) { dentro = true; break; } }
        if (dentro) continue;
        tri.Add(ia); tri.Add(ib); tri.Add(ic); idx.RemoveAt(i); achou = true; break;
      }
      if (!achou) {   // resto degenerado: corta o vertice mais convexo
        int melhor = -1; float mc = float.MinValue;
        for (int i = 0; i < idx.Count; i++) { float cr = Cruz(p[idx[(i + idx.Count - 1) % idx.Count]], p[idx[i]], p[idx[(i + 1) % idx.Count]]); if (cr > mc) { mc = cr; melhor = i; } }
        forcou = true; sb.AppendLine($"  AVISO: orelha forcada (resto {idx.Count}, cruz {mc:E1})");
        int fa = idx[(melhor + idx.Count - 1) % idx.Count], fb = idx[melhor], fc = idx[(melhor + 1) % idx.Count];
        if (mc > 0) { tri.Add(fa); tri.Add(fb); tri.Add(fc); } idx.RemoveAt(melhor); }
    }
    if (idx.Count == 3) { tri.Add(idx[0]); tri.Add(idx[1]); tri.Add(idx[2]); }
    return tri;
  }

  /// <summary>Unidades de UV por metro de malha na submalha 0 (mediana).</summary>
  static float DensidadeUV(Mesh m) {
    var v = m.vertices; var uv = m.uv; var t = m.GetTriangles(0); var r = new List<float>();
    for (int i = 0; i < t.Length; i += 3) { float aw = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude; if (aw < 1e-4f) continue;
      var d1 = uv[t[i + 1]] - uv[t[i]]; var d2 = uv[t[i + 2]] - uv[t[i]]; float au = Mathf.Abs(d1.x * d2.y - d1.y * d2.x); if (au > 0) r.Add(Mathf.Sqrt(au / aw)); }
    r.Sort(); return r.Count > 0 ? r[r.Count / 2] : 0.5f;
  }

  static Mesh Fechar(Mesh m) {
    var lacos = Lacos(m, 0); float k = DensidadeUV(m);
    var V = m.vertices.ToList(); var N = m.normals.ToList(); var T = m.tangents.ToList(); var U = m.uv.ToList();
    bool temT = T.Count == V.Count; bool temU2 = m.uv2 != null && m.uv2.Length == V.Count; var U2 = temU2 ? m.uv2.ToList() : null;
    var subs = Enumerable.Range(0, m.subMeshCount).Select(s => m.GetTriangles(s).ToList()).ToList();
    int novosTri = 0; float areaTot = 0;
    var centro = m.bounds.center;
    foreach (var l in lacos) {
      float zmin = l.Min(p => p.z), zmax = l.Max(p => p.z);
      if (zmax - zmin > 0.002f) { sb.AppendLine($"  laco nao plano em z ({zmin:F3}..{zmax:F3}), {l.Count} v - deixado"); continue; }
      float z = (zmin + zmax) / 2; var n = new Vector3(0, 0, Mathf.Sign(z - centro.z));
      var p2 = l.Select(p => new Vector2(p.x, p.y)).ToList(); var tri = Orelhas(p2);
      if (forcou) {   // chanfro do pe da transicao desce ~1 cm abaixo da linha do chao e cruza a base (laco auto-cruzado, sob o piso):
        // triangula com esses pontos levados a 11 mm (ficam colineares e saem); os vertices reais nao mudam
        sb.AppendLine("  refazendo com o pe a 11 mm"); p2 = p2.Select(q => new Vector2(q.x, Mathf.Max(q.y, 0.011f))).ToList(); tri = Orelhas(p2); }
      int b0 = V.Count;
      foreach (var p in l) { V.Add(new Vector3(p.x, p.y, z)); N.Add(n);
        U.Add(new Vector2((n.z > 0 ? p.x : -p.x) * k, p.y * k)); if (temT) T.Add(new Vector4(n.z > 0 ? 1 : -1, 0, 0, 1)); if (temU2) U2.Add(Vector2.zero); }
      for (int i = 0; i < tri.Count; i += 3) {
        int a = tri[i], b = tri[i + 1], c = tri[i + 2];
        var fn = Vector3.Cross(l[b] - l[a], l[c] - l[a]); areaTot += fn.magnitude / 2;
        if (Vector3.Dot(fn, n) < 0) { var x = b; b = c; c = x; }   // frente (Unity: cross(b-a,c-a)) para fora
        subs[0].Add(b0 + a); subs[0].Add(b0 + b); subs[0].Add(b0 + c); novosTri++;
      }
      sb.AppendLine($"  {m.name}: laco {l.Count} v em z={z:F2} normal z={n.z:F0} -> {tri.Count / 3} triangulos");
    }
    var nm = new Mesh { name = m.name + "_lateral", indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : m.indexFormat };
    nm.SetVertices(V); nm.SetNormals(N); nm.SetUVs(0, U); if (temT) nm.SetTangents(T); if (temU2) nm.SetUVs(1, U2);
    nm.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) nm.SetTriangles(subs[s], s);
    nm.RecalculateBounds();
    sb.AppendLine($"  {m.name}: densidade UV {k:F3}/m, +{novosTri} tri (area {areaTot:F2} m2), lacos abertos depois: {Lacos(nm, 0).Count}");
    foreach (var r in Lacos(nm, 0)) { var bb = new Bounds(r[0], Vector3.zero); foreach (var q in r) bb.Encapsulate(q); sb.AppendLine($"    resto: {r.Count} v, min {bb.min.ToString("F4")} max {bb.max.ToString("F4")}"); }
    return nm;
  }

  public static string Run() {
    if (EditorApplication.isPlaying && MODO == "aplicar") return "ABORTADO: em Play";
    var orig = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Mesh>().Where(x => x.name.StartsWith("SM_Concreto_")).ToList();
    var troca = new Dictionary<Mesh, Mesh>();
    foreach (var m in orig) {
      var nm = Fechar(m);
      if (MODO != "aplicar") { troca[m] = nm; continue; }
      var cam = PASTA + nm.name + ".asset"; var ex = AssetDatabase.LoadAssetAtPath<Mesh>(cam);
      if (ex == null) { AssetDatabase.CreateAsset(nm, cam); ex = nm; } else { EditorUtility.CopySerialized(nm, ex); EditorUtility.SetDirty(ex); }
      troca[m] = ex;
    }
    if (MODO != "aplicar") return "SECO\n" + sb;
    AssetDatabase.SaveAssets();
    var cena = EditorSceneManager.GetSceneByPath(CENA); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(CENA, OpenSceneMode.Additive); abri = true; }
    int nf = 0, nc = 0;
    foreach (var raiz in cena.GetRootGameObjects()) {
      foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && troca.TryGetValue(mf.sharedMesh, out var nv)) {
        Undo.RecordObject(mf, "t01"); mf.sharedMesh = nv; EditorUtility.SetDirty(mf); PrefabUtility.RecordPrefabInstancePropertyModifications(mf); nf++;
        var t = mf.transform; var c = t.name; while (t.parent != null) { t = t.parent; c = t.name + "/" + c; } sb.AppendLine("  MeshFilter " + c + " -> " + nv.name); }
      foreach (var mc in raiz.GetComponentsInChildren<MeshCollider>(true)) if (mc.sharedMesh && troca.TryGetValue(mc.sharedMesh, out var nv)) {
        Undo.RecordObject(mc, "t01"); mc.sharedMesh = nv; EditorUtility.SetDirty(mc); PrefabUtility.RecordPrefabInstancePropertyModifications(mc); nc++;
        var t = mc.transform; var c = t.name; while (t.parent != null) { t = t.parent; c = t.name + "/" + c; } sb.AppendLine("  MeshCollider " + c + " -> " + nv.name); }
    }
    sb.AppendLine($"trocados: {nf} MeshFilter, {nc} MeshCollider");
    if (nf > 0 || nc > 0) { EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("salva=" + EditorSceneManager.SaveScene(cena)); }
    if (abri) EditorSceneManager.CloseScene(cena, true);
    return sb.ToString();
  }
}

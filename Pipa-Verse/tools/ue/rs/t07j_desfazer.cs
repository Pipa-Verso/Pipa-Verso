// 12/11/2026 (t07, Eduardo no vídeo Prédios.mp4: "As janelas aqui estão bugadas, ó."): o LOD1 dos 56 prédios gerados do Centro
// (PrediosCentro/Reais = Predio_Q*, PrediosCentro/T31 = T31_*) foi feito em 20/10 por otimiza_lod_predios.cs com o UnityMeshSimplifier
// (q 0,2, agressividade 7, sem preservar bordas). As janelas desses prédios são caixas soltas (caixilho de alumínio, 2 folhas de vidro,
// peitoril, grade de barras de 1,6 cm, ar-condicionado): o simplificador junta vértices de caixas diferentes e as janelas viram
// "garranchos" (vidro/caixilho/grade esmagados uns nos outros) — e ainda com ~80% dos triângulos (caixa solta não simplifica).
// O mesmo LOD1 é o anel "médio" da build (SetorCidade) e a fonte da versão distante (WebSetores).
// Correção (LOD1 montado por regra, sem mover NENHUM vértice — só escolhe triângulos do original):
//  - Corpo, Cobertura: a malha original (são leves: 270–700 triângulos);
//  - Fachada: sem grade de ferro e sem ar-condicionado (de longe não se veem); caixilho de alumínio, peitoril e faixa de laje só com a
//    face da frente (a que olha para a rua); vidro e requadro do vão inteiros;
//  - Terreo: porta de aço, grade e alumínio só com a face da frente; Sacadas: grade e alumínio só com a face da frente.
// ARG: "simular" (só mede, não grava) | "aplicar" (grava LOD/<glb>_LOD1j.asset, troca as malhas do LOD1 e salva a cena)
//      | "desfazer" (volta as malhas q20 antigas de LOD/<glb>_LOD1.asset, que ficam guardadas até o Eduardo aprovar).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "desfazer";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/PrediosCentro/LOD";
  static readonly string[] ORIGENS = { "/PrediosCentro/Reais/", "/PrediosCentro/T31/" };
  const float PERTO_PAREDE = 0.6f;   // m: face "da frente" = até 0,6 m para dentro da parede (o caixilho fica 0,15 m recuado)

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var log = new System.Text.StringBuilder();
    var grupos = new List<(LODGroup g, string glb)>();
    foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var src = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(g.gameObject)).Replace('\\', '/');
      if (!ORIGENS.Any(o => src.Contains(o))) continue;
      grupos.Add((g, System.IO.Path.GetFileNameWithoutExtension(src))); }
    if (grupos.Count == 0) return "ERRO: nenhum prédio Reais/T31 com LODGroup na cena aberta (" + EditorSceneManager.GetActiveScene().path + ")";
    long triVelho = 0, triNovo = 0, triOrig = 0; int vertMovidosVelho = 0, vertTotalVelho = 0, trocados = 0, semPar = 0;
    var matsDesconhecidos = new HashSet<string>(); var porArquivo = new Dictionary<string, List<Mesh>>();
    foreach (var (g, glb) in grupos) {
      var lods = g.GetLODs(); if (lods.Length < 2) { log.AppendLine($"{g.name}: só {lods.Length} LOD"); continue; }
      var raiz = g.transform;
      if (Vector3.Dot(raiz.up, Vector3.up) < 0.99f) { log.AppendLine($"{g.name}: raiz inclinada, pulei"); continue; }
      var l0 = lods[0].renderers.Where(r => r != null).ToArray(); var l1 = lods[lods.Length - 1].renderers.Where(r => r != null).ToArray();
      // caixa das PAREDES (Corpo) no espaço da raiz: decide qual face olha para a rua
      var corpo = l0.Where(r => r.name.StartsWith("Corpo")).ToArray(); if (corpo.Length == 0) corpo = l0;
      Vector3 mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
      foreach (var r in corpo) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var M = raiz.worldToLocalMatrix * r.localToWorldMatrix;
        foreach (var v in mf.sharedMesh.vertices) { var p = M.MultiplyPoint3x4(v); mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); } }
      Vector3 C = (mn + mx) / 2, H = (mx - mn) / 2;
      foreach (var r1 in l1) {
        var mf1 = r1.GetComponent<MeshFilter>(); if (!mf1 || !mf1.sharedMesh) continue;
        var nome0 = r1.name.EndsWith("_LOD1") ? r1.name.Substring(0, r1.name.Length - 5) : r1.name;
        var r0 = l0.Where(r => r.name == nome0).OrderBy(r => (r.transform.position - r1.transform.position).sqrMagnitude).FirstOrDefault();
        if (r0 == null || (r0.transform.position - r1.transform.position).magnitude > 0.01f) { semPar++; continue; }
        var orig = r0.GetComponent<MeshFilter>().sharedMesh; var atual = mf1.sharedMesh;
        triOrig += Tri(orig); triVelho += Tri(atual);
        if (ARG == "desfazer") {
          var velho = AssetDatabase.LoadAllAssetsAtPath($"{PASTA}/{glb}_LOD1.asset").OfType<Mesh>().FirstOrDefault(m => m.name == $"{glb}__{orig.name}__{orig.vertexCount}__q20");
          var volta = velho != null ? velho : (Tri(orig) < 300 ? orig : null);
          if (volta == null) { log.AppendLine($"desfazer: sem malha antiga para {glb}/{nome0}"); continue; }
          mf1.sharedMesh = volta; trocados++; continue; }
        // medida do LOD1 atual: vértices que NÃO existem no original (= foram movidos pelo simplificador)
        var conj = new HashSet<Vector3Int>(orig.vertices.Select(Q));
        foreach (var v in atual.vertices) { vertTotalVelho++; if (!conj.Contains(Q(v))) vertMovidosVelho++; }
        Mesh novo;
        if (nome0.StartsWith("Corpo") || nome0.StartsWith("Cobertura")) novo = orig;
        else {
          var M = raiz.worldToLocalMatrix * r0.localToWorldMatrix;
          novo = Filtrar(orig, r0.sharedMaterials, nome0, M, C, H, $"{glb}__{orig.name}__{orig.vertexCount}__j", matsDesconhecidos);
          if (!porArquivo.TryGetValue(glb, out var lista)) porArquivo[glb] = lista = new List<Mesh>(); lista.Add(novo); }
        triNovo += Tri(novo);
        if (ARG == "aplicar") { mf1.sharedMesh = novo; trocados++; } } }
    if (ARG == "aplicar") {
      foreach (var kv in porArquivo) {
        var arq = $"{PASTA}/{kv.Key}_LOD1j.asset"; AssetDatabase.DeleteAsset(arq);
        AssetDatabase.CreateAsset(kv.Value[0], arq); foreach (var m in kv.Value.Skip(1)) AssetDatabase.AddObjectToAsset(m, arq); }
      AssetDatabase.SaveAssets(); }
    if (ARG == "aplicar" || ARG == "desfazer") { var c = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(c); EditorSceneManager.SaveScene(c); }
    return $"{ARG}: prédios {grupos.Count}, renderizadores LOD1 trocados {trocados}, sem par {semPar} | triângulos: LOD0 das mesmas peças {triOrig / 1000}k, " +
           $"LOD1 antigo {triVelho / 1000}k, LOD1 novo {triNovo / 1000}k | LOD1 antigo: {vertMovidosVelho}/{vertTotalVelho} vértices fora do lugar " +
           $"({(vertTotalVelho > 0 ? 100.0 * vertMovidosVelho / vertTotalVelho : 0):F1}%); LOD1 novo: 0 (só triângulos do original) | " +
           $"materiais sem regra: {string.Join(",", matsDesconhecidos)}\n{log}";
  }
  static long Tri(Mesh m) { long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3; return t; }
  static Vector3Int Q(Vector3 v) => new Vector3Int(Mathf.RoundToInt(v.x * 1000), Mathf.RoundToInt(v.y * 1000), Mathf.RoundToInt(v.z * 1000));

  // material → regra: 0 inteiro, 1 só face da frente, 2 fora
  static int Regra(string parte, string mat) {
    bool tem(params string[] k) => k.Any(x => mat.Contains(x));
    if (parte.StartsWith("Fachada")) { if (tem("Grade_ferro", "Ar_condicionado")) return 2; if (tem("Aluminio", "Granito_peitoril", "Laje_aparente", "Faixa")) return 1; return 0; }
    if (parte.StartsWith("Terreo")) return tem("Porta_aco", "Grade_ferro", "Aluminio") ? 1 : 0;
    if (parte.StartsWith("Sacadas")) return tem("Grade_ferro", "Aluminio") ? 1 : 0;
    return 0; }

  static Mesh Filtrar(Mesh o, Material[] mats, string parte, Matrix4x4 M, Vector3 C, Vector3 H, string nome, HashSet<string> desconhecidos) {
    var V = o.vertices; var N = o.normals; var T = o.tangents; var U0 = new List<Vector2>(); o.GetUVs(0, U0); var U1 = new List<Vector2>(); o.GetUVs(1, U1);
    var Cor = o.colors;
    var mapa = new Dictionary<int, int>(); var nv = new List<int>(); var subs = new List<List<int>>();
    for (int s = 0; s < o.subMeshCount; s++) {
      var mat = mats != null && mats.Length > 0 ? mats[Mathf.Min(s, mats.Length - 1)] : null; var mn = mat ? mat.name : "";
      int regra = Regra(parte, mn);
      if (regra == 0 && !new[] { "Reboco", "Parede", "Vidro", "Pedra", "Placa", "Laje", "Faixa", "Granito", "Aluminio", "Grade", "Porta", "Ar_cond", "Caixa" }.Any(k => mn.Contains(k))) desconhecidos.Add(parte + ":" + mn);
      var tri = o.GetTriangles(s); var fica = new List<int>();
      if (regra != 2)
        for (int i = 0; i < tri.Length; i += 3) {
          if (regra == 1) {
            Vector3 a = V[tri[i]], b = V[tri[i + 1]], c = V[tri[i + 2]];
            Vector3 n = (N != null && N.Length == V.Length) ? (N[tri[i]] + N[tri[i + 1]] + N[tri[i + 2]]) : Vector3.Cross(b - a, c - a);
            n = M.MultiplyVector(n).normalized; var cen = M.MultiplyPoint3x4((a + b + c) / 3f) - C;
            if (Mathf.Abs(n.y) > 0.3f) continue;
            int ax = Mathf.Abs(n.x) > Mathf.Abs(n.z) ? 0 : 2;
            if (Mathf.Abs(n[ax]) < 0.9f || Mathf.Sign(n[ax]) != Mathf.Sign(cen[ax]) || Mathf.Abs(cen[ax]) < H[ax] - PERTO_PAREDE) continue; }
          for (int k = 0; k < 3; k++) { int vi = tri[i + k]; if (!mapa.TryGetValue(vi, out var ni)) { ni = nv.Count; mapa[vi] = ni; nv.Add(vi); } fica.Add(ni); } }
      subs.Add(fica); }
    var m = new Mesh { name = nome }; if (nv.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
    m.SetVertices(nv.Select(i => V[i]).ToList());
    if (N != null && N.Length == V.Length) m.SetNormals(nv.Select(i => N[i]).ToList());
    if (T != null && T.Length == V.Length) m.SetTangents(nv.Select(i => T[i]).ToList());
    if (U0.Count == V.Length) m.SetUVs(0, nv.Select(i => U0[i]).ToList());
    if (U1.Count == V.Length) m.SetUVs(1, nv.Select(i => U1[i]).ToList());
    if (Cor != null && Cor.Length == V.Length) m.SetColors(nv.Select(i => Cor[i]).ToList());
    m.subMeshCount = subs.Count; for (int s = 0; s < subs.Count; s++) m.SetTriangles(subs[s], s, false);
    m.RecalculateBounds(); m.UploadMeshData(false); return m; }
}

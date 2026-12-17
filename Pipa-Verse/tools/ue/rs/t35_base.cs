// t35 (12/11/2026) — Eduardo: "Tem essa cerca aí mas tá faltando coisa embaixo dela." Balaustrada (guarda-corpo) da Laje Nova passando
// por cima de um desnível sem nada embaixo (mureta solta no ar). Fecha o vão com uma BASE DE CONTENÇÃO maciça, mesmo desenho e acabamento:
// cada aresta de baixo das faces verticais da mureta/pilares que está sem chão (> 5 cm) desce em parede até 12 cm DENTRO do chão real
// (raio para baixo ignorando a própria cerca), mesma normal, material da mureta (LN_pilar), UV em metros. Objeto novo
// <cerca>_Base_T35 (irmão da cerca, MeshCollider). ARG: "simular|aplicar;xmin;xmax;zmin;zmax" (sem caixa = a cerca inteira).
// CERCAS = caminhos separados por |. Só fora do Play. Desfazer = apagar <cerca>_Base_T35 (a cerca original não é tocada).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string ARG = "@ARG@"; const string CERCAS = "@CERCAS@";
  const string PASTA = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/T35";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play";
    var a = ARG.Split(';'); bool aplicar = a[0] == "aplicar"; var ci = CultureInfo.InvariantCulture;
    bool caixa = a.Length >= 5; float x0 = 0, x1 = 0, z0 = 0, z1 = 0;
    if (caixa) { x0 = float.Parse(a[1], ci); x1 = float.Parse(a[2], ci); z0 = float.Parse(a[3], ci); z1 = float.Parse(a[4], ci); }
    var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
    if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
    Physics.SyncTransforms();
    var rel = new List<string>();
    foreach (var caminho in CERCAS.Split('|')) {
      var go = GameObject.Find(caminho); if (!go) { rel.Add("sem " + caminho); continue; }
      var velho = go.transform.parent.Find(go.name + "_Base_T35");
      if (velho && aplicar) { Object.DestroyImmediate(velho.gameObject); Physics.SyncTransforms(); }
      var mf = go.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var tr = go.transform; var V = m.vertices; var W = new Vector3[V.Length];
      for (int i = 0; i < V.Length; i++) W[i] = tr.TransformPoint(V[i]);
      var meus = new HashSet<Collider>(go.GetComponentsInChildren<Collider>());
      // fundo da cerca: menor y por célula de 0,25 m; só desce parede a partir de arestas no fundo LOCAL (não pé de balaústre sobre a mureta)
      var cel = new Dictionary<long, float>(); System.Func<float, float, long> K = (x, z) => ((long)Mathf.FloorToInt(x / 0.25f) << 32) ^ (uint)Mathf.FloorToInt(z / 0.25f);
      foreach (var w in W) { var k = K(w.x, w.z); if (!cel.TryGetValue(k, out var y0) || w.y < y0) cel[k] = w.y; }
      System.Func<Vector3, float> Fundo = p => { float mn = 1e9f; int cx = Mathf.FloorToInt(p.x / 0.25f), cz = Mathf.FloorToInt(p.z / 0.25f);
        for (int a2 = -2; a2 <= 2; a2++) for (int c2 = -2; c2 <= 2; c2++) if (cel.TryGetValue(((long)(cx + a2) << 32) ^ (uint)(cz + c2), out var yy)) mn = Mathf.Min(mn, yy); return mn; };
      var cacheChao = new Dictionary<Vector3Int, float>();
      System.Func<Vector3, float> Chao = p => {
        var k = new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
        if (cacheChao.TryGetValue(k, out var yy)) return yy;
        var hs = Physics.RaycastAll(p + Vector3.up * 0.30f, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore)
          .Where(h => !meus.Contains(h.collider) && !h.collider.name.EndsWith("_Base_T35")).OrderBy(h => h.distance).ToArray();
        yy = hs.Length > 0 ? hs[0].point.y : float.NaN; cacheChao[k] = yy; return yy; };
      var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nu = new List<Vector2>(); var nt = new List<int>(); var feitas = new HashSet<long>();
      int arestas = 0; float maxVao = 0, somaArea = 0; var trechos = new List<Vector3>();
      for (int s = 0; s < m.subMeshCount; s++) {
        var t = m.GetTriangles(s);
        for (int i = 0; i < t.Length; i += 3) {
          var A = W[t[i]]; var B = W[t[i + 1]]; var C = W[t[i + 2]];
          var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.2f) continue; // só faces verticais
          int[] id = { t[i], t[i + 1], t[i + 2] }; float ymin = Mathf.Min(A.y, Mathf.Min(B.y, C.y));
          for (int e = 0; e < 3; e++) {
            int ia = id[e], ib = id[(e + 1) % 3]; var P = W[ia]; var Q = W[ib];
            if (Mathf.Abs(P.y - ymin) > 0.005f || Mathf.Abs(Q.y - ymin) > 0.005f) continue;          // aresta de baixo da face
            if (P.y > Fundo(P) + 0.02f || Q.y > Fundo(Q) + 0.02f) continue;                           // não é o fundo da cerca
            var mid = (P + Q) * 0.5f; if (caixa && (mid.x < x0 || mid.x > x1 || mid.z < z0 || mid.z > z1)) continue;
            long kk = ia < ib ? ((long)ia << 32) | (uint)ib : ((long)ib << 32) | (uint)ia; if (feitas.Contains(kk)) continue;
            var dn = -n * 0.04f; // mede o chão 4 cm para DENTRO da mureta (na quina de um muro o raio não escorrega para o nível de baixo)
            float gP = Chao(P + dn), gQ = Chao(Q + dn), gM = Chao(mid + dn);
            float vP = float.IsNaN(gP) ? 40 : P.y - gP, vQ = float.IsNaN(gQ) ? 40 : Q.y - gQ, vM = float.IsNaN(gM) ? 40 : mid.y - gM;
            if (Mathf.Max(vP, Mathf.Max(vQ, vM)) <= 0.05f) continue;                                  // apoiada: nada a fazer
            if (float.IsNaN(gP) || float.IsNaN(gQ)) { rel.Add($"SEM CHÃO até 40 m em {mid:F1}"); continue; }
            feitas.Add(kk); arestas++; maxVao = Mathf.Max(maxVao, Mathf.Max(vP, Mathf.Max(vQ, vM))); if (trechos.Count < 4000) trechos.Add(mid);
            int seg = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(P, Q) / 0.5f)); var dir = Q - P; var d1 = dir.normalized;
            for (int k = 0; k < seg; k++) {
              var p0 = Vector3.Lerp(P, Q, (float)k / seg); var p1 = Vector3.Lerp(P, Q, (float)(k + 1) / seg);
              float c0 = Chao(p0 + dn), c1 = Chao(p1 + dn); if (float.IsNaN(c0)) c0 = gP; if (float.IsNaN(c1)) c1 = gQ;
              var b0 = new Vector3(p0.x, Mathf.Min(c0, p0.y) - 0.12f, p0.z); var b1 = new Vector3(p1.x, Mathf.Min(c1, p1.y) - 0.12f, p1.z);
              int bi = nv.Count; nv.Add(p0); nv.Add(p1); nv.Add(b1); nv.Add(b0); for (int q = 0; q < 4; q++) nn.Add(n);
              float u0 = Vector3.Dot(p0, d1), u1 = Vector3.Dot(p1, d1);
              nu.Add(new Vector2(u0, p0.y)); nu.Add(new Vector2(u1, p1.y)); nu.Add(new Vector2(u1, b1.y)); nu.Add(new Vector2(u0, b0.y));
              // mesma convenção da face de origem (n = cross(B-A, C-A) é o lado visível): o triângulo novo tem cruz no sentido de n
              var cr = Vector3.Cross(p1 - p0, b0 - p0);
              if (Vector3.Dot(cr, n) > 0) { nt.Add(bi); nt.Add(bi + 1); nt.Add(bi + 3); nt.Add(bi + 1); nt.Add(bi + 2); nt.Add(bi + 3); }
              else { nt.Add(bi); nt.Add(bi + 3); nt.Add(bi + 1); nt.Add(bi + 1); nt.Add(bi + 3); nt.Add(bi + 2); }
              somaArea += Vector3.Distance(p0, p1) * ((p0.y - b0.y) + (p1.y - b1.y)) * 0.5f;
            }
          }
        }
      }
      string resumo = $"{caminho}: arestas sem apoio {arestas}, maior vão {maxVao:F2} m, parede nova {somaArea:F1} m², {nv.Count} vértices";
      if (trechos.Count > 0) { var bb = new Bounds(trechos[0], Vector3.zero); foreach (var p in trechos) bb.Encapsulate(p); resumo += $", caixa {bb.min:F1}..{bb.max:F1}"; }
      rel.Add(resumo);
      // trechos agrupados (para foto / relatório)
      var grupos = new List<List<Vector3>>(); foreach (var p in trechos) { var g = grupos.FirstOrDefault(gg => gg.Any(q => (q - p).sqrMagnitude < 2.25f)); if (g == null) grupos.Add(new List<Vector3> { p }); else g.Add(p); }
      foreach (var g in grupos.OrderByDescending(g => g.Count).Take(30)) { var bb = new Bounds(g[0], Vector3.zero); foreach (var p in g) bb.Encapsulate(p); rel.Add($"   trecho {g.Count} arestas {bb.min:F1}..{bb.max:F1}"); }
      if (aplicar && nv.Count > 0) {
        if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1", "T35");
        var novo = new GameObject(go.name + "_Base_T35"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(novo, cena);
        novo.transform.SetParent(go.transform.parent, false); novo.layer = go.layer;
        GameObjectUtility.SetStaticEditorFlags(novo, GameObjectUtility.GetStaticEditorFlags(go));
        var piv = trechos.Aggregate(Vector3.zero, (acc, p) => acc + p) / trechos.Count; piv = new Vector3(Mathf.Round(piv.x), Mathf.Round(piv.y), Mathf.Round(piv.z));
        novo.transform.position = piv; novo.transform.rotation = Quaternion.identity; novo.transform.localScale = Vector3.one;
        var ms = new Mesh(); ms.name = go.name + "_Base_T35"; ms.indexFormat = nv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        ms.SetVertices(nv.Select(p => p - piv).ToList()); ms.SetNormals(nn); ms.SetUVs(0, nu); ms.SetTriangles(nt, 0); ms.RecalculateBounds(); ms.RecalculateTangents();
        var arq = PASTA + "/" + ms.name + ".asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(ms, arq);
        novo.AddComponent<MeshFilter>().sharedMesh = ms; var mr = novo.AddComponent<MeshRenderer>(); var mrv = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mrv.sharedMaterials[0]; mr.shadowCastingMode = mrv.shadowCastingMode; mr.receiveShadows = mrv.receiveShadows;
        var mc = novo.AddComponent<MeshCollider>(); mc.sharedMesh = ms;
        rel.Add($"criado {novo.name} mat {mr.sharedMaterial.name} pivô {piv}");
      }
    }
    if (aplicar) { EditorSceneManager.MarkSceneDirty(cena); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(cena); }
    if (abri && !aplicar) EditorSceneManager.CloseScene(cena, true);
    else if (abri) EditorSceneManager.CloseScene(cena, true);
    var txt = string.Join("\n", rel); System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/base_" + a[0] + ".txt", txt);
    return txt.Replace("\n", " | ");
  }
}

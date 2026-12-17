// agente C2 (setores-2) 04/11/2026: levantamento para a versão distante v6 — o que é pesado/alto, que shaders, metálico,
// cor por vértice, lightmap, e quanta memória as malhas v5 ocupam. Só lê (não grava a cena).
using System.Collections.Generic; using System.Linq; using System.Text; using UnityEditor; using UnityEngine; using UnityEngine.Profiling;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var sb = new StringBuilder();
    // memória das malhas v5 já geradas
    long memV5 = 0, vtxV5 = 0, triV5 = 0; int nV5 = 0, stride = 0;
    foreach (var g in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/WebGerado/Setores" })) {
      var m = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(g)); if (m == null) continue;
      nV5++; memV5 += Profiler.GetRuntimeMemorySizeLong(m); vtxV5 += m.vertexCount; triV5 += m.GetIndexCount(0) / 3; stride = m.GetVertexBufferStride(0);
    }
    sb.AppendLine($"v5: {nV5} malhas, {vtxV5 / 1000} mil vértices (stride {stride} B), {triV5 / 1000} mil tri, memória (editor, inclui cópia CPU) {memV5 / 1048576} MB; só GPU ≈ {(vtxV5 * stride + triV5 * 3 * 4) / 1048576} MB");
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var cel = PipaVerse.Web.WebSetores.Coletar(cena, out int fora, out _, out _);
    long tL = 0, tH = 0, tAlto = 0, tPeq = 0, vL = 0, vH = 0; int nL = 0, nH = 0, nAlto = 0, nPeq = 0;
    var porShader = new Dictionary<string, long>(); var cores = 0L; var metal = new List<float>(); long tLm = 0; int lm = 0;
    var heavyRend = new HashSet<Renderer>();
    foreach (var c in cel.Values) foreach (var (m, mt, mats) in c.proxy) {
      if (m == null) continue;
      long t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetIndexCount(s) / 3;
      var b = GeometryUtility.CalculateBounds(new[] { m.bounds.min, m.bounds.max }, mt); float alt = b.size.y, tam = b.size.magnitude;
      bool pesado = t > PipaVerse.Web.WebSetores.INTACTO;
      if (pesado) { nH++; tH += t; vH += m.vertexCount; } else { nL++; tL += t; vL += m.vertexCount; }
      if (alt > 20f) { nAlto++; tAlto += t; }
      if (tam < 6f) { nPeq++; tPeq += t; }
      if (m.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) cores += t;
      for (int s = 0; s < mats.Length && s < m.subMeshCount; s++) {
        var mat = mats[s]; if (mat == null) continue; long ts = m.GetIndexCount(s) / 3;
        var k = mat.shader.name; porShader[k] = (porShader.TryGetValue(k, out var x) ? x : 0) + ts;
        if (mat.HasProperty("metallicFactor")) metal.Add(mat.GetFloat("metallicFactor"));
      }
    }
    sb.AppendLine($"células {cel.Count}, fora {fora}; versão distante (LOD mais simples, ≥3 m): leves (≤{PipaVerse.Web.WebSetores.INTACTO} tri) {nL} itens {tL / 1000} mil tri {vL / 1000} mil vért; pesados {nH} itens {tH / 1000} mil tri {vH / 1000} mil vért; altos >20 m {nAlto} itens {tAlto / 1000} mil tri; pequenos <6 m {nPeq} itens {tPeq / 1000} mil tri; com cor por vértice {cores / 1000} mil tri");
    foreach (var kv in porShader.OrderByDescending(k => k.Value).Take(12)) sb.AppendLine($"  shader {kv.Key}: {kv.Value / 1000} mil tri");
    if (metal.Count > 0) sb.AppendLine($"  glTF metallicFactor: {metal.Count} usos, média {metal.Average():F2}, =1: {metal.Count(v => v > 0.99f)}, =0: {metal.Count(v => v < 0.01f)}");
    foreach (var c in cel.Values) foreach (var r in c.detalhe) if (r != null && r.lightmapIndex >= 0 && r.lightmapIndex < 65534) lm++;
    sb.AppendLine($"  renderers de detalhe com lightmap: {lm}; LightmapSettings.lightmaps {LightmapSettings.lightmaps.Length}");
    // os pesados: por raiz de objeto (pai com LODGroup ou o próprio)
    var raizes = new Dictionary<string, (int n, long t, float alt, string cel)>();
    foreach (var c in cel.Values) foreach (var r in c.detalhe) {
      if (r == null) continue; var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
      var g = r.GetComponentInParent<LODGroup>(true);
      var lods = g != null ? g.GetLODs() : null;
      if (g != null && !lods[lods.Length - 1].renderers.Contains(r)) continue;
      long t = f.sharedMesh.triangles.Length / 3; if (t <= PipaVerse.Web.WebSetores.INTACTO) continue;
      var raiz = r.transform; for (int i = 0; i < 6 && raiz.parent != null && raiz.parent.parent != null && raiz.parent.parent.parent != null; i++) raiz = raiz.parent;
      var k = raiz.name; (int n, long t, float alt, string cel) o = raizes.TryGetValue(k, out var y) ? y : (0, 0L, 0f, c.chave.ToString());
      raizes[k] = (o.n + 1, o.t + t, Mathf.Max(o.alt, r.bounds.size.y), o.cel);
    }
    sb.AppendLine($"  pesados por raiz (top 25 de {raizes.Count}):");
    foreach (var kv in raizes.OrderByDescending(k => k.Value.t).Take(25)) sb.AppendLine($"    {kv.Key}: {kv.Value.n} malhas, {kv.Value.t / 1000} mil tri, altura {kv.Value.alt:F0} m, célula {kv.Value.cel}");
    // renderers totais de detalhe que pertencem a pesados (para manter como detalhe)
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/prints/setores/v6_diag.txt", sb.ToString());
    return sb.ToString();
  }
}

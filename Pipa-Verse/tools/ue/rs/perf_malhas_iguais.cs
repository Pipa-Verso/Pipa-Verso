// 05/11/2026 (agente L, "malhas-iguais"): malhas e materiais IDÊNTICOS em assets separados na cena aberta (modo de edição).
// Malha: hash exato dos bytes de vértice (todos os canais: posição, normal, tangente, UVs, cor) + índices + layout + submalhas.
// Material: shader + todas as propriedades do shader (texturas por ID + escala/offset), keywords, fila, instancing, passes.
// Desenhos estimados: trios distintos (malha, submalha, material) dos MeshRenderer ativos — o GRD instancia só o mesmo trio.
using UnityEngine; using UnityEngine.Rendering; using System.Text; using System.Linq; using System.Collections.Generic; using Unity.Collections;
public static class Script {
  static ulong H(ulong h, uint v) { h ^= v; h *= 1099511628211UL; return h; }
  static void Bytes(NativeArray<byte> a, ref ulong h1, ref ulong h2) {
    int n4 = a.Length / 4; var u = a.GetSubArray(0, n4 * 4).Reinterpret<uint>(1);
    for (int i = 0; i < n4; i++) { uint v = u[i]; h1 = H(h1, v); h2 = (h2 ^ v) * 0x9E3779B97F4A7C15UL + (ulong)i; }
    for (int i = n4 * 4; i < a.Length; i++) { h1 = H(h1, a[i]); h2 = (h2 ^ a[i]) * 0x9E3779B97F4A7C15UL; } }
  public static string Run() {
    var t0 = System.Diagnostics.Stopwatch.StartNew();
    var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var mcs = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    // ---- malhas distintas usadas por MeshFilter
    var malhas = new Dictionary<int, Mesh>();
    foreach (var mf in mfs) { var m = mf.sharedMesh; if (m != null) malhas[m.GetInstanceID()] = m; }
    var lista = malhas.Values.ToList(); var chave = new Dictionary<int, string>(); int falhas = 0; long bytesDup = 0;
    var tamanho = new Dictionary<int, long>();
    for (int b = 0; b < lista.Count; b += 128) {
      var lote = lista.Skip(b).Take(128).ToList();
      Mesh.MeshDataArray arr; try { arr = Mesh.AcquireReadOnlyMeshData(lote); } catch { falhas += lote.Count; continue; }
      try {
        for (int k = 0; k < lote.Count; k++) {
          var m = lote[k]; var d = arr[k]; ulong h1 = 14695981039346656037UL, h2 = 7UL;
          var sb = new StringBuilder(); sb.Append(d.vertexCount).Append('|').Append(d.indexFormat).Append('|').Append(d.subMeshCount);
          long tam = 0;
          for (int s = 0; s < d.vertexBufferCount; s++) { var v = d.GetVertexData<byte>(s); Bytes(v, ref h1, ref h2); tam += v.Length; }
          var ix = d.GetIndexData<byte>(); Bytes(ix, ref h1, ref h2); tam += ix.Length;
          for (int s = 0; s < d.subMeshCount; s++) { var sd = d.GetSubMesh(s); sb.Append('|').Append(sd.indexStart).Append(',').Append(sd.indexCount).Append(',').Append(sd.baseVertex).Append(',').Append((int)sd.topology); }
          foreach (var at in m.GetVertexAttributes()) sb.Append('|').Append((int)at.attribute).Append((int)at.format).Append(at.dimension).Append(at.stream);
          sb.Append("|bs").Append(m.blendShapeCount).Append("|bp").Append(m.bindposes.Length);
          sb.Append('|').Append(h1.ToString("x16")).Append(h2.ToString("x16"));
          chave[m.GetInstanceID()] = sb.ToString(); tamanho[m.GetInstanceID()] = tam;
        }
      } finally { arr.Dispose(); }
    }
    // canônica = malha de menor ID de cada grupo
    var grupos = chave.GroupBy(kv => kv.Value).ToList(); var canon = new Dictionary<int, int>();
    foreach (var g in grupos) { int c = g.Min(x => x.Key); foreach (var x in g) { canon[x.Key] = c; if (x.Key != c) bytesDup += tamanho[x.Key]; } }
    int gruposDup = grupos.Count(g => g.Count() > 1), malhasSobra = chave.Count - grupos.Count;
    // candidatos "quase iguais" (mesma contagem de vértices/índices e bounds a 1 mm) que o hash exato separou
    string Quase(Mesh m) { long ic = 0; for (int s = 0; s < m.subMeshCount; s++) ic += m.GetIndexCount(s); var bb = m.bounds; return m.vertexCount + "|" + ic + "|" + m.subMeshCount + "|" + bb.center.ToString("F3") + bb.size.ToString("F3"); }
    int gruposQuase = lista.GroupBy(Quase).Count();
    // ---- materiais
    var mats = new Dictionary<int, Material>();
    foreach (var r in rends) foreach (var m in r.sharedMaterials) if (m != null) mats[m.GetInstanceID()] = m;
    string Ass(Material m) {
      var sh = m.shader; var sb = new StringBuilder(sh != null ? sh.name + "#" + sh.GetInstanceID() : "null");
      if (sh != null) for (int i = 0; i < sh.GetPropertyCount(); i++) { var n = sh.GetPropertyName(i); var ty = sh.GetPropertyType(i); sb.Append('|');
        switch (ty) { case ShaderPropertyType.Texture: var tx = m.GetTexture(n); sb.Append(tx != null ? tx.GetInstanceID() : 0).Append(m.GetTextureScale(n).ToString("R")).Append(m.GetTextureOffset(n).ToString("R")); break;
          case ShaderPropertyType.Color: case ShaderPropertyType.Vector: sb.Append(m.GetVector(n).ToString("R")); break;
          case ShaderPropertyType.Int: sb.Append(m.GetInteger(n)); break;
          default: sb.Append(m.GetFloat(n).ToString("R")); break; } }
      sb.Append('|').Append(string.Join(",", m.shaderKeywords.OrderBy(x => x))).Append('|').Append(m.renderQueue).Append('|').Append(m.enableInstancing).Append('|').Append(m.doubleSidedGI).Append('|').Append(m.globalIlluminationFlags);
      sb.Append('|').Append(m.GetTag("RenderType", false));
      foreach (var p in new[] { "ShadowCaster", "DepthOnly", "MotionVectors", "SRPDefaultUnlit" }) sb.Append(m.GetShaderPassEnabled(p) ? '1' : '0');
      return sb.ToString(); }
    var mAss = mats.ToDictionary(kv => kv.Key, kv => Ass(kv.Value));
    var mGr = mAss.GroupBy(kv => kv.Value).ToList(); var mCanon = new Dictionary<int, int>();
    foreach (var g in mGr) { int c = g.Min(x => x.Key); foreach (var x in g) mCanon[x.Key] = c; }
    var topMat = mGr.Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).Take(10).Select(g => g.Count() + "x " + mats[g.First().Key].name);
    // ---- desenhos estimados (renderizadores ativos)
    var antes = new HashSet<(int, int, int)>(); var soMalha = new HashSet<(int, int, int)>(); var depois = new HashSet<(int, int, int)>();
    int ativos = 0, mudam = 0, lm = 0, subs = 0;
    var porNome = new Dictionary<string, int>();
    foreach (var r in rends) {
      if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var mf = r.GetComponent<MeshFilter>(); var me = mf != null ? mf.sharedMesh : null; if (me == null) continue;
      ativos++; if (r.lightmapIndex >= 0 && r.lightmapIndex < 65534) lm++;
      int id = me.GetInstanceID(); int cid = canon.TryGetValue(id, out var c) ? c : id; if (cid != id) { mudam++; var nm = me.name; porNome[nm] = porNome.TryGetValue(nm, out var q) ? q + 1 : 1; }
      var ms = r.sharedMaterials;
      for (int s = 0; s < me.subMeshCount; s++) { var mat = s < ms.Length ? ms[s] : null; if (mat == null) continue; subs++; int mid = mat.GetInstanceID();
        antes.Add((id, s, mid)); soMalha.Add((cid, s, mid)); depois.Add((cid, s, mCanon.TryGetValue(mid, out var cm) ? cm : mid)); } }
    var top = porNome.OrderByDescending(kv => kv.Value).Take(15).Select(kv => kv.Value + "x " + kv.Key);
    const float MB = 1048576f;
    return $"[{t0.Elapsed.TotalSeconds:F0} s] MeshRenderer {rends.Length} (ativos c/ malha {ativos}, submalhas {subs}, c/ lightmap {lm}); MeshFilter {mfs.Length}; MeshCollider {mcs.Length}\n" +
      $"MALHAS distintas (MeshFilter): {chave.Count} (falha leitura {falhas}) -> {grupos.Count} geometrias únicas; {gruposDup} grupos com duplicata; {malhasSobra} malhas são cópias ({bytesDup / MB:F0} MB duplicados); quase-iguais (contagem+bounds 1 mm): {gruposQuase} grupos\n" +
      $"MATERIAIS distintos: {mats.Count} -> {mGr.Count} únicos ({mats.Count - mGr.Count} cópias). mais repetidos: {string.Join("; ", topMat)}\n" +
      $"renderizadores ativos que trocariam de malha: {mudam}\n" +
      $"DESENHOS (trios malha x submalha x material) antes {antes.Count} -> só malhas {soMalha.Count} -> malhas+materiais {depois.Count}  (a menos: {antes.Count - depois.Count})\n" +
      $"malhas mais duplicadas (por renderizador): {string.Join("; ", top)}";
  } }

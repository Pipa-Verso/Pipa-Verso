// T7 (20/10/2026): os PosteEnergia_LN que saíram da pista (t7_varrer mover) levam junto os fios (Fios_LN_a_b) e ramais (Ramal_LN_*):
// cada vértice do fio anda o deslocamento do poste × (1 − t), t = posição ao longo do vão (0 no poste movido, 1 na outra ponta).
// Posição antiga = backup da cena (tools/agentes_20-10/T7_rua_curva/antes). Malha copiada para asset novo (Recortes/T7). Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var ln = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_LajeNova");
    var antigos = new Dictionary<string, Vector3> {
      { "013", new Vector3(0.4471588f, 6.0f, 12.820862f) }, { "014", new Vector3(-30.290352f, 6.15f, 7.987671f) },
      { "017", new Vector3(-93.36996f, 1.4477539f, -21.198975f) }, { "018", new Vector3(-95.28572f, 0.14999962f, -54.30307f) },
      { "021", new Vector3(-62.635315f, 6.0f, 6.249237f) }, { "023", new Vector3(-100.60294f, 1.4183655f, -19.635712f) } };
    var sb = new System.Text.StringBuilder(); Directory.CreateDirectory("Assets/PipaVerse/Cenario/ReeloCity/Recortes/T7");
    var deltas = new Dictionary<string, (Vector3 velho, Vector3 d)>();
    foreach (var kv in antigos) { var p = ln.Find("PosteEnergia_LN_" + kv.Key); if (!p) continue; var velho = ln.TransformPoint(kv.Value); deltas[kv.Key] = (velho, p.position - velho); sb.Append($"poste {kv.Key} delta {deltas[kv.Key].d:F2}\n"); }
    Vector3 PostePos(string id) { var p = ln.Find("PosteEnergia_LN_" + id); if (!p) return Vector3.positiveInfinity; return deltas.ContainsKey(id) ? deltas[id].velho : p.position; }
    foreach (Transform f in ln) {
      var mf = f.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var alvos = new List<(Vector3 a, Vector3 b, Vector3 d)>();   // (poste movido antigo, outra ponta, deslocamento)
      if (f.name.StartsWith("Fios_LN_")) { var ids = f.name.Substring(8).Split('_'); if (ids.Length < 2) continue;
        foreach (var (x, y) in new[] { (ids[0], ids[1]), (ids[1], ids[0]) }) if (deltas.ContainsKey(x)) alvos.Add((deltas[x].velho, PostePos(y), deltas[x].d)); }
      else if (f.name.StartsWith("Ramal_LN_")) {
        var V0 = mf.sharedMesh.vertices.Select(v => f.TransformPoint(v)).ToArray();
        foreach (var kv in deltas) { var pv = kv.Value.velho; var perto = V0.Any(v => new Vector2(v.x - pv.x, v.z - pv.z).magnitude < 1.5f);
          if (!perto) continue; var longe = V0.OrderByDescending(v => new Vector2(v.x - pv.x, v.z - pv.z).magnitude).First(); alvos.Add((pv, longe, kv.Value.d)); } }
      if (alvos.Count == 0) continue;
      var m = Object.Instantiate(mf.sharedMesh); m.name = f.name + "_T7"; var V = m.vertices;
      for (int i = 0; i < V.Length; i++) { var w = f.TransformPoint(V[i]);
        foreach (var (a, b, d) in alvos) { var ab = new Vector2(b.x - a.x, b.z - a.z); float t = Mathf.Clamp01(Vector2.Dot(new Vector2(w.x - a.x, w.z - a.z), ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); w += d * (1 - t); }
        V[i] = f.InverseTransformPoint(w); }
      m.vertices = V; m.RecalculateBounds();
      var cam = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T7/" + m.name + ".asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(cam)) AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
      mf.sharedMesh = m; var mc = f.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = m; EditorUtility.SetDirty(f.gameObject);
      sb.Append($"{f.name}: {alvos.Count} ponta(s) acompanhando\n"); }
    AssetDatabase.SaveAssets(); var c = ln.gameObject.scene; EditorSceneManager.MarkSceneDirty(c); sb.Append("salva=" + EditorSceneManager.SaveScene(c));
    return sb.ToString().Replace("\n", " | ");
  }
}

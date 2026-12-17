using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
// 21/10/2026 (Eduardo: "onde tiver essa textura escura coloca a textura da calçada"): LN_piso_escuro -> Rua_Calcada_LajeNova,
// com UV planar de mundo a 2,00 m por repetição (a mesma densidade da calçada R1). Malha nova salva como asset; a original fica.
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  var cal = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/Ruas/Rua_Calcada_LajeNova.mat");
  if (!cal) return "sem material da calçada";
  var pasta = "Assets/PipaVerse/Cenario/ReeloCity/Malhas_piso_calcada"; if (!AssetDatabase.IsValidFolder(pasta)) AssetDatabase.CreateFolder("Assets/PipaVerse/Cenario/ReeloCity", "Malhas_piso_calcada");
  var antes = new System.Text.StringBuilder();
  string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    var ms = r.sharedMaterials; int sl = System.Array.FindIndex(ms, m => m && m.name == "LN_piso_escuro"); if (sl < 0) continue;
    var mf = r.GetComponent<MeshFilter>(); var m0 = mf.sharedMesh;
    antes.AppendLine(P(r.transform) + " | malha=" + AssetDatabase.GetAssetPath(m0) + "::" + m0.name + " | mats=" + string.Join(",", ms.Select(x => x ? AssetDatabase.GetAssetPath(x) : "null")));
    int tris = m0.GetTriangles(sl).Length / 3;
    if (tris > 0) {
      var m = Object.Instantiate(m0); m.name = m0.name + "_calcada";
      var v = m.vertices; var uv = m.uv; var M = r.transform.localToWorldMatrix;
      var usados = new HashSet<int>(m.GetTriangles(sl)); var outros = new HashSet<int>();
      for (int s = 0; s < m.subMeshCount; s++) if (s != sl) foreach (var i in m.GetTriangles(s)) outros.Add(i);
      // vértice compartilhado com outro submesh: duplica para não mudar a UV do degrau
      var vl = v.ToList(); var ul = uv.ToList(); var nl = m.normals.ToList(); var tl = m.tangents.Length > 0 ? m.tangents.ToList() : null;
      var mapa = new Dictionary<int,int>(); var t = m.GetTriangles(sl);
      for (int k = 0; k < t.Length; k++) { int i = t[k]; if (!outros.Contains(i)) continue;
        if (!mapa.TryGetValue(i, out var j)) { j = vl.Count; vl.Add(v[i]); ul.Add(uv[i]); nl.Add(nl[i]); if (tl != null) tl.Add(tl[i]); mapa[i] = j; } t[k] = j; }
      var subs = Enumerable.Range(0, m.subMeshCount).Select(s => s == sl ? t : m.GetTriangles(s)).ToArray();
      m.SetVertices(vl); m.SetNormals(nl); if (tl != null) m.SetTangents(tl);
      foreach (var i in t.Distinct()) { var w = M.MultiplyPoint(vl[i]); ul[i] = new Vector2(w.x, w.z) / 2.0f; }
      m.SetUVs(0, ul); for (int s = 0; s < subs.Length; s++) m.SetTriangles(subs[s], s);
      m.RecalculateTangents(); m.RecalculateBounds();
      var cam = pasta + "/" + r.name + "_calcada.asset"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
      mf.sharedMesh = m; o.AppendLine(r.name + ": malha nova " + cam + " (" + mapa.Count + " vértices duplicados na borda)");
    }
    ms[sl] = cal; r.sharedMaterials = ms; EditorUtility.SetDirty(r); EditorUtility.SetDirty(mf);
    o.AppendLine(P(r.transform) + " slot " + sl + " -> Rua_Calcada_LajeNova (tris " + tris + ")");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/piso_escuro/antes/estado_antes.txt", antes.ToString());
  AssetDatabase.SaveAssets();
  var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); bool ok = EditorSceneManager.SaveScene(cena);
  o.AppendLine("cena " + cena.name + " salva=" + ok);
  int rest = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Count(r => r.sharedMaterials.Any(x => x && x.name == "LN_piso_escuro"));
  o.AppendLine("restam com LN_piso_escuro: " + rest);
  return o.ToString();
}}

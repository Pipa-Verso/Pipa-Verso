// T22 (21/10/2026) fase A: lista de malhas únicas (cena ReeloCity + prefabs + Resources), SÓ LEITURA. Saída: mapa_lista.tsv
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq; using System.Text;
public static class Script {
  class Uso { public Mesh m; public float esc = 1f; public Matrix4x4 mat = Matrix4x4.identity; public bool temMat; public int nCena; public List<string> ex = new List<string>(); public HashSet<string> prefabs = new HashSet<string>(); public bool resources; }
  static Dictionary<Mesh, Uso> usos = new Dictionary<Mesh, Uso>();
  static HashSet<Renderer> lodBaixo = new HashSet<Renderer>();
  static string Caminho(Transform t) { var s = new List<string>(); while (t != null) { s.Add(t.name); t = t.parent; } s.Reverse(); return string.Join("/", s); }
  static float Esc(Transform t) { var l = t.lossyScale; return (Mathf.Abs(l.x) + Mathf.Abs(l.y) + Mathf.Abs(l.z)) / 3f; }
  static bool NomeLod(string n) => n.Contains("_LOD1") || n.Contains("_LOD2") || n.Contains("_LOD3") || n.EndsWith("LOD1") || n.EndsWith("LOD2");
  static void MarcarLod(GameObject raiz) { foreach (var g in raiz.GetComponentsInChildren<LODGroup>(true)) { var lods = g.GetLODs(); for (int i = 1; i < lods.Length; i++) foreach (var r in lods[i].renderers) if (r) lodBaixo.Add(r); } }
  static void Um(Mesh m, Renderer r, Transform t, string prefab, bool cena) {
    if (m == null || lodBaixo.Contains(r) || NomeLod(m.name) || NomeLod(t.name)) return;
    if (!usos.TryGetValue(m, out var u)) { u = new Uso { m = m, esc = Esc(t) }; usos[m] = u; }
    if (cena) { if (!u.temMat) { u.mat = t.localToWorldMatrix; u.temMat = true; u.esc = Esc(t); } u.nCena++; if (u.ex.Count < 2) u.ex.Add(Caminho(t)); }
    else u.prefabs.Add(prefab);
  }
  static void Coletar(GameObject raiz, string prefab, bool cena) {
    foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) { var r = mf.GetComponent<MeshRenderer>(); if (r) Um(mf.sharedMesh, r, mf.transform, prefab, cena); }
    foreach (var sk in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Um(sk.sharedMesh, sk, sk.transform, prefab, cena);
  }
  public static string Run() {
    var t0 = System.DateTime.Now;
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    foreach (var r in cena.GetRootGameObjects()) MarcarLod(r);
    foreach (var r in cena.GetRootGameObjects()) Coletar(r, null, true);
    foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })) { var p = AssetDatabase.GUIDToAssetPath(g); var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (go == null) continue; MarcarLod(go); Coletar(go, p, false); }
    foreach (var g in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets" })) { var p = AssetDatabase.GUIDToAssetPath(g); if (!p.Contains("/Resources/")) continue; foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>()) { if (NomeLod(m.name)) continue; if (!usos.TryGetValue(m, out var u)) { u = new Uso { m = m }; usos[m] = u; } u.resources = true; } }
    var sb = new StringBuilder(); int n = 0;
    foreach (var u in usos.Values) {
      var asset = AssetDatabase.GetAssetPath(u.m); if (asset.StartsWith("Packages/")) continue;
      var gid = GlobalObjectId.GetGlobalObjectIdSlow(u.m).ToString();
      var M = u.mat; string mat = string.Join(",", Enumerable.Range(0, 16).Select(i => M[i].ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
      sb.Append($"{gid}\t{u.m.name}\t{asset}\t{u.esc.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}\t{u.nCena}\t{string.Join(" ; ", u.prefabs.Take(3))}{(u.prefabs.Count > 3 ? $" (+{u.prefabs.Count - 3})" : "")}\t{(u.resources ? "sim" : "")}\t{string.Join(" ; ", u.ex)}\t{mat}\n"); n++;
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T22_barbearia_lowpoly/mapa_lista.tsv", sb.ToString());
    return $"malhas={n} tempo={(System.DateTime.Now - t0).TotalSeconds:F1}s";
  }
}

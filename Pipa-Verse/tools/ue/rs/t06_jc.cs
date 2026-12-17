using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var p in new[]{"Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Casas.asset","Assets/PipaVerse/Cenario/ReeloCity/Malhas/06_Apoio.asset","Assets/PipaVerse/Cenario/ReeloCity/Malhas/LajeNova_v2_LN_Predios.asset"}) {
  foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().Where(x => x.name.Contains("janela_casa"))) {
  s += $"{p} {m.name} b={m.bounds.center:F3}/{m.bounds.size:F3}\n";
  var v = m.vertices; var nn = m.normals;
  for (int i = 0; i < m.subMeshCount; i++) { var t = m.GetTriangles(i); var idx = t.Distinct().ToArray(); var mn = idx.Aggregate(Vector3.one * 99, (q, k) => Vector3.Min(q, v[k])); var mx = idx.Aggregate(-Vector3.one * 99, (q, k) => Vector3.Max(q, v[k]));
    var navg = idx.Aggregate(Vector3.zero, (q, k) => q + nn[k]).normalized;
    s += $" sub{i}: tris {t.Length / 3} verts {idx.Length} min {mn:F3} max {mx:F3} n {navg:F2}\n"; } } }
  return s; } }

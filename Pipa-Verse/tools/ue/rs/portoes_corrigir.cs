// [07/10/2026] Item 10 (malha dentro de outra, portões do Parque): pilar da cerca dentro do pilar do portão (dois pilares encavalados)
// e painel de grade da cerca atravessando a passagem do portão -> desligados (não apagados). Desfazer: religar os listados.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).ToList(); var s = ""; int n = 0;
  var pilaresPortao = rs.Where(r => r.name.Contains("Portao_") && r.name.Contains("_pilar")).ToList();
  var pisos = rs.Where(r => r.name.Contains("Portao_") && r.name.EndsWith("_piso")).ToList();
  foreach (var c in rs.Where(r => r.name.StartsWith("Cerca_pilar"))) {
    if (pilaresPortao.Any(p => { var a = p.bounds; var b = c.bounds; if (!a.Intersects(b)) return false; var d = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min); return d.x > 0.1f && d.z > 0.1f; })) { c.gameObject.SetActive(false); n++; s += c.name + " (dentro do pilar do portão); "; } }
  foreach (var g in rs.Where(r => r.name.StartsWith("Cerca_grade"))) {
    foreach (var p in pisos) { var a = p.bounds; a.Expand(new Vector3(-0.8f, 2f, -0.8f)); if (a.Intersects(g.bounds)) { g.gameObject.SetActive(false); n++; s += g.name + " (atravessa " + p.name + "); "; break; } } }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"desligados {n}: {s}";
} }

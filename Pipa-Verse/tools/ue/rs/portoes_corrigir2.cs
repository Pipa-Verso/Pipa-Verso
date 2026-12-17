// [07/10/2026] Correção do portoes_corrigir: religa os painéis de grade desligados e só desliga o que atravessa a PASSAGEM (caixa entre os
// dois pilares do portão, encolhida 0,3 m) por mais de 0,5 m. Os pilares de cerca dentro do pilar do portão continuam desligados.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var todos = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList(); var s = "";
  foreach (var n in new[] { "Cerca_grade_145", "Cerca_grade_087", "Cerca_grade_121", "Cerca_grade_028", "Cerca_grade_029", "Cerca_grade_057" }) { var r = todos.FirstOrDefault(x => x.name == n); if (r) r.gameObject.SetActive(true); }
  int des = 0;
  foreach (var g in todos.Select(r => r.transform.parent).Where(p => p && p.name.StartsWith("Portao_")).Distinct()) {
    var p1 = g.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name.EndsWith("_pilar_1")); var p2 = g.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.name.EndsWith("_pilar_2")); if (!p1 || !p2) continue;
    var a = p1.bounds.center; var b = p2.bounds.center; var mn = Vector3.Min(a, b); var mx = Vector3.Max(a, b);
    var ax = (b - a); ax.y = 0; bool emX = Mathf.Abs(ax.x) > Mathf.Abs(ax.z);
    var pass = new Bounds((a + b) / 2f, new Vector3(emX ? Mathf.Abs(ax.x) - 0.9f : 0.6f, 4f, emX ? 0.6f : Mathf.Abs(ax.z) - 0.9f));
    foreach (var gr in todos.Where(r => r.name.StartsWith("Cerca_grade") && r.gameObject.activeSelf)) {
      if (!pass.Intersects(gr.bounds)) continue; var d = Vector3.Min(pass.max, gr.bounds.max) - Vector3.Max(pass.min, gr.bounds.min);
      if ((emX ? d.x : d.z) > 0.5f) { gr.gameObject.SetActive(false); des++; s += $"{gr.name} atravessa a passagem de {g.name}; "; } } }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"painéis religados 6; desligados na passagem {des}: {s}";
} }

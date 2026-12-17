// [19/10/2026] Depois de ln_mais_casas.cs: apaga árvores, arbustos e trechos de fio que atravessam as casas novas da Laje
// (não têm colisor, o OverlapBox não via) e tira as casas novas que pegam em portão de casa vizinha. Salva; conta !u!115.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var mais = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas/LajeNova_mais");
  var todos = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => !r.transform.IsChildOf(mais)).ToList();
  var apagar = new HashSet<GameObject>(); var casasFora = new HashSet<GameObject>();
  foreach (Transform t in mais) {
    var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var bb = b; bb.Expand(new Vector3(-0.6f, -0.4f, -0.6f)); bb.min = new Vector3(bb.min.x, b.min.y + 0.3f, bb.min.z);
    foreach (var r in todos) {
      if (!r) continue; var rb = r.bounds; if (rb.size.x > 40 || rb.size.z > 40 || !rb.Intersects(bb)) continue;
      if (r.name.StartsWith("Arvore") || r.name.StartsWith("Arbusto") || r.name.StartsWith("Fios_")) apagar.Add(r.gameObject);
      else if (r.name.Contains("portao")) casasFora.Add(t.gameObject);
    }
  }
  int a = 0, c = 0;
  foreach (var g in apagar) if (g) { Object.DestroyImmediate(g); a++; }
  foreach (var g in casasFora) if (g) { Object.DestroyImmediate(g); c++; }
  var cena = mais.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena); bool salvo = EditorSceneManager.SaveScene(cena);
  int u115 = System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(System.IO.Path.GetFullPath(cena.path)), @"--- !u!115 ").Count;
  return $"apagados {a} (árvores/arbustos/fios), casas tiradas {c}, ficam {mais.childCount}, salvo={salvo}, !u!115={u115}";
} }

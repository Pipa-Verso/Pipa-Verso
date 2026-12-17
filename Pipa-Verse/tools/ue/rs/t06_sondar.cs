// t06 (janelas acesas à noite): SÓ LÊ — abre a ReeloCity aditiva (se não estiver aberta), lista vidros e peças das aberturas, fecha sem gravar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var path = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  var cena = SceneManager.GetSceneByPath(path); bool abri = false;
  var t0 = System.DateTime.Now;
  if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); abri = true; }
  var s = new System.Text.StringBuilder(); s.Append($"abrir {(System.DateTime.Now-t0).TotalSeconds:F0}s abri={abri}\n");
  var re = new Regex("vidro|glass|vidrio|window|janela", RegexOptions.IgnoreCase);
  var mats = new Dictionary<string,int>(); var raizes = new Dictionary<string,int>();
  int nr = 0;
  foreach (var r in cena.GetRootGameObjects()) s.Append($"RAIZ {r.name} {r.transform.childCount} ativo={r.activeSelf}\n");
  foreach (var r in cena.GetRootGameObjects()) foreach (var mr in r.GetComponentsInChildren<MeshRenderer>(true)) {
    nr++;
    foreach (var m in mr.sharedMaterials) { if (m == null || !re.IsMatch(m.name)) continue;
      var k = m.name + " [" + m.shader.name + " surf=" + (m.HasProperty("_Surface") ? m.GetFloat("_Surface") : -1) + "]"; mats[k] = mats.TryGetValue(k, out var c) ? c + 1 : 1;
      var t = mr.transform; var cam = ""; for (int i = 0; i < 3 && t != null; i++) { t = t.parent; } 
      var p = mr.transform; var nomes = new List<string>(); while (p != null) { nomes.Insert(0, p.name); p = p.parent; }
      var kk = string.Join("/", nomes.Take(Mathf.Min(3, nomes.Count - 1))); raizes[kk] = raizes.TryGetValue(kk, out var c2) ? c2 + 1 : 1; }
  }
  s.Append($"renderers {nr}\nMATERIAIS VIDRO:\n"); foreach (var kv in mats.OrderByDescending(x => x.Value)) s.Append($"  {kv.Value} {kv.Key}\n");
  s.Append("ONDE:\n"); foreach (var kv in raizes.OrderByDescending(x => x.Value).Take(60)) s.Append($"  {kv.Value} {kv.Key}\n");
  foreach (var a in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var b = a.Dados.bytes; int pp = 0; s.Append($"ABERT {a.name} pai={(a.transform.parent ? a.transform.parent.name : "-")}\n");
    for (int q = 0; q < a.Pecas.Length; q++) { var pc = a.Pecas[q]; int n = System.BitConverter.ToInt32(b, pp); pp += 4 + n * 64;
      var me = pc.Perto; s.Append($"  {q} n={n} {(me ? me.name + " sub=" + me.subMeshCount + " tam=" + me.bounds.size.ToString("F2") + " leg=" + me.isReadable : "-")} mats={string.Join(",", pc.Materiais.Select(m => m ? m.name : "-").Distinct())}\n"); }
  }
  if (abri) EditorSceneManager.CloseScene(cena, true);
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t06_janelas_noite/sondar.txt", s.ToString());
  return "ok " + s.Length;
} }

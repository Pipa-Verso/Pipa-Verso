using UnityEngine; using UnityEditor; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var re = new Regex("caminho|alameda|trilha|piso|passeio|calcad|chao|ch[aã]o|praca|ligacao|asfalt|deck|quadra|rampa|patamar|laje|base|plataforma|ponte|degrau|escada|campo|gramado", RegexOptions.IgnoreCase);
  var rs = GameObject.Find("ReeloCityBairros").GetComponentsInChildren<MeshRenderer>(false).Where(r => re.IsMatch(r.name) && !r.GetComponent<Collider>() && r.bounds.size.x * r.bounds.size.z > 4f && r.bounds.size.y < Mathf.Max(r.bounds.size.x, r.bounds.size.z) * 0.5f).ToList();
  int n = 0; var nomes = new System.Collections.Generic.List<string>();
  foreach (var r in rs) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; if (System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/ab.txt").Trim() == "aplicar") { r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; } n++; nomes.Add(r.transform.parent.name + "/" + r.name + $"({r.bounds.size.x:F0}x{r.bounds.size.z:F0})"); }
  if (System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/ab.txt").Trim() == "aplicar") UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"{n}: " + string.Join(", ", nomes.Take(80));
} }

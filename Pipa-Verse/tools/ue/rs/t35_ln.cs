// t35 12/11: guarda-corpos da Laje Nova (e outros "Guarda*"): base de cada trecho (menor y por célula de 0,25 m) e o chão logo abaixo
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  var cena = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity"); bool abri = false;
  if (!cena.isLoaded) { cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive); abri = true; }
  Physics.SyncTransforms();
  var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => { var n = m.name.ToLower(); return (n.Contains("guarda") || n.Contains("mureta") || n.Contains("parapeito")) && m.sharedMesh; }).ToList();
  var outp = new List<string>(); var resumo = new List<string>();
  foreach (var mf in mfs) {
    var tr = mf.transform; var v = mf.sharedMesh.vertices; var cel = new Dictionary<(int,int), Vector3>();
    foreach (var lv in v) { var w = tr.TransformPoint(lv); var k = (Mathf.FloorToInt(w.x / 0.25f), Mathf.FloorToInt(w.z / 0.25f)); if (!cel.TryGetValue(k, out var o) || w.y < o.y) cel[k] = w; }
    var meus = new HashSet<Collider>(mf.GetComponentsInChildren<Collider>()); foreach (var c in mf.GetComponents<Collider>()) meus.Add(c);
    int n = 0, nv = 0; float mx = 0; var ex = new List<string>();
    foreach (var kv in cel) { var p = kv.Value; float mloc = 1e9f; for (int a = -2; a <= 2; a++) for (int c = -2; c <= 2; c++) if (cel.TryGetValue((kv.Key.Item1 + a, kv.Key.Item2 + c), out var q)) mloc = Mathf.Min(mloc, q.y); if (p.y > mloc + 0.01f) continue; n++;
      var hs = Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 30f).Where(h => !meus.Contains(h.collider)).OrderBy(h => h.distance).ToArray();
      float gap = hs.Length > 0 ? hs[0].distance - 0.3f : 30f;
      if (gap > 0.05f) { nv++; mx = Mathf.Max(mx, gap); if (ex.Count < 400) ex.Add($"{p.x:F1};{p.y:F2};{p.z:F1};{gap:F2};{(hs.Length>0?hs[0].collider.name:"-")}"); } }
    var b = mf.GetComponent<Renderer>() ? mf.GetComponent<Renderer>().bounds : new Bounds();
    string path = tr.name; var t = tr.parent; while (t) { path = t.name + "/" + path; t = t.parent; }
    resumo.Add($"{path} v{v.Length} col{meus.Count} b[{b.min:F0}..{b.max:F0}] celulas{n} comVao{nv} max{mx:F2}");
    outp.Add("## " + path); outp.AddRange(ex);
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/ln_vaos.txt", string.Join("\n", resumo) + "\n" + string.Join("\n", outp));
  if (abri) EditorSceneManager.CloseScene(cena, true);
  return string.Join(" | ", resumo.Where(r => !r.Contains("comVao0 ")));
} }

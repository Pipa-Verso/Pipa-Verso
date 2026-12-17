// t10 (12/11/2026): só leitura - lista renderers grandes de grama/terra/campo na cena aberta
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); sb.Append("cena="+UnityEngine.SceneManagement.SceneManager.GetActiveScene().path+"\n");
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.size.x * b.size.z < 1500f) continue;
    var mats = string.Join(",", r.sharedMaterials.Where(m=>m).Select(m=>m.name+"["+(m.mainTexture?m.mainTexture.name:"-")+"]"));
    var low = (r.name+mats).ToLower();
    if (!(low.Contains("gram")||low.Contains("grass")||low.Contains("terra")||low.Contains("campo")||low.Contains("campao")||low.Contains("dirt")||low.Contains("chao")||low.Contains("solo")||low.Contains("parque")||low.Contains("ground"))) continue;
    var t = r.transform; string p = t.name; while (t.parent) { t = t.parent; p = t.name + "/" + p; }
    sb.Append($"{p} | ativo={r.gameObject.activeInHierarchy} | c={b.center.x:F0},{b.center.y:F1},{b.center.z:F0} s={b.size.x:F0}x{b.size.z:F0} | {mats}\n");
  }
  return sb.ToString();
}}

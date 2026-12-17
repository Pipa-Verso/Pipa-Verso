using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora";
  var j = GameObject.Find("Jogador"); var sb = new StringBuilder();
  foreach (var r in j.GetComponentsInChildren<Renderer>(true)) {
    var ms = r.sharedMaterials.Where(m => m != null).Select(m => m.shader.name.Replace("Shader Graphs/", "") + ":" + m.name).ToArray();
    if (!ms.Any(x => x.Contains("Hair") || x.ToLower().Contains("cabelo") || x.ToLower().Contains("hair"))) continue;
    string path = r.name; var t = r.transform.parent; while (t != null && t != j.transform) { path = t.name + "/" + path; t = t.parent; }
    var smr = r as SkinnedMeshRenderer;
    sb.Append($"{path} [{r.GetType().Name} ativo {r.gameObject.activeInHierarchy} enabled {r.enabled} vis {r.isVisible}] {(smr ? smr.sharedMesh?.name + " ossos " + smr.bones.Length + " raiz " + (smr.rootBone ? smr.rootBone.name : "-") : "")} mats {string.Join(",", ms)} || "); }
  return sb.ToString().Replace("\"", "'"); } }

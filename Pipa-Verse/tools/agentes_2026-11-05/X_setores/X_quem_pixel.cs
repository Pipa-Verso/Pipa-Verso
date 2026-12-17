// agente X: em Play, o que está nos pixels (x,y da foto, origem em cima) — colisor atingido, renderers perto, material/textura
using System.Linq; using System.Text; using UnityEngine; using PipaVerse.Mundo;
public static class Script {
  public static string Run() {
    var cam = Camera.main; var sb = new StringBuilder();
    var pts = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/X_setores/X_pixels.txt").Trim().Split(';');
    foreach (var pt in pts) {
      var a = pt.Trim().Split(','); float x = float.Parse(a[0]), y = float.Parse(a[1]);
      var ray = cam.ScreenPointToRay(new Vector3(x, Screen.height - y, 0));
      var hits = Physics.RaycastAll(ray, 1500f).OrderBy(h => h.distance).Take(2);
      foreach (var h in hits) {
        sb.Append($"px({x},{y}) d={h.distance:F0} colisor={h.collider.name} pai={(h.collider.transform.parent ? h.collider.transform.parent.name : "")}\n");
        var rs = h.collider.GetComponentsInChildren<MeshRenderer>(true).Concat(h.collider.transform.parent ? h.collider.transform.parent.GetComponentsInChildren<MeshRenderer>(true) : new MeshRenderer[0]).Distinct().Take(6);
        foreach (var r in rs) {
          var g = r.GetComponentInParent<LODGroup>();
          sb.Append($"   r={r.name} lodg={(g ? g.name + " lods=" + g.lodCount : "-")} mats=");
          foreach (var m in r.sharedMaterials) { if (!m) continue; Texture t = m.HasProperty("baseColorTexture") ? m.GetTexture("baseColorTexture") : m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.HasProperty("_MapaCor") ? m.GetTexture("_MapaCor") : null;
            sb.Append($"[{m.name} | {m.shader.name} | tex={(t ? t.name + " " + t.width : "-")}] "); }
          sb.Append("\n");
        }
      }
    }
    return sb.ToString();
  }
}

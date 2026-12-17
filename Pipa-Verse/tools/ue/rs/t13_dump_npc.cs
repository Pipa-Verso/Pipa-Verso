// T13 v3: (só leitura) pessoas/bicicletas perto do telhado das fotos (4.5, 13, -82)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var c = new Vector3(4.5f, 13f, -82f);
  foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>()) {
    if (EditorUtility.IsPersistent(r)) continue; if ((r.bounds.center - c).magnitude > 40f) continue;
    if (!(r is SkinnedMeshRenderer) && r.bounds.size.y < 0.5f) continue;
    var t = r.transform; string cam = t.name; for (int i = 0; i < 5 && t.parent; i++) { t = t.parent; cam = t.name + "/" + cam; }
    if (!(r is SkinnedMeshRenderer) && !cam.ToLower().Contains("bike") && !cam.ToLower().Contains("bmx") && !cam.ToLower().Contains("bici") && !cam.ToLower().Contains("npc") && !cam.ToLower().Contains("avatar")) continue;
    sb.Append($"{cam} tipo={r.GetType().Name} on={r.enabled} ativo={r.gameObject.activeInHierarchy} flags={r.gameObject.hideFlags} cena={r.gameObject.scene.name} centro={r.bounds.center.ToString("F1")}\n");
  }
  return sb.Length == 0 ? "nada" : sb.ToString();
}}

// O12L (15/11): só lê. Cena aberta, chão (raios) nos pontos das faixas que cruzam prédios e caixa real dos LP_ citados.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using UnityEngine.SceneManagement;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    sb.Append("play=" + EditorApplication.isPlaying + " cenas: ");
    for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); sb.Append(c.path + (c.isDirty ? "(SUJA)" : "") + " "); }
    sb.Append("\n");
    if (EditorApplication.isPlaying) return sb.ToString();
    Physics.SyncTransforms();
    foreach (var n in new[] { "LP_72_high_rise_office_building", "LP_B58_apartamento_residencial", "LP_52_residential", "LP_residencial_a_beira-mar", "LP_15_nine_story_building_of_the_post_soviet", "LP_99_tower_residential_modern_apartment_build", "LP_93_mega_moduler_apartment_building" }) {
      var lg = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(l => l.name == n);
      if (lg == null) { sb.Append(n + " NÃO ACHADO\n"); continue; }
      var bc = lg.GetComponentInChildren<BoxCollider>(true);
      sb.Append($"{n} pai={lg.transform.parent?.name} pos={lg.transform.position:F2} rot={lg.transform.eulerAngles:F0} col.bounds={(bc ? bc.bounds.min.ToString("F2") + ".." + bc.bounds.max.ToString("F2") : "-")}\n");
    }
    var pts = new[] { new Vector2(232, 313.45f), new Vector2(232, 309.95f), new Vector2(232, 318f), new Vector2(475.45f, 433), new Vector2(471.95f, 433), new Vector2(-208.75f, 233), new Vector2(-212.25f, 233), new Vector2(528.89f, 382), new Vector2(532.39f, 380), new Vector2(411.5f, 526f) };
    foreach (var p in pts) {
      var hs = Physics.RaycastAll(new Vector3(p.x, 80, p.y), Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(6);
      sb.Append($"({p.x},{p.y}): " + string.Join(" | ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("F2") + (h.collider.GetComponentInParent<LODGroup>() is LODGroup g ? "[" + g.name + "]" : ""))) + "\n");
    }
    return sb.ToString();
  }
}

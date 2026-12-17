using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate); Physics.SyncTransforms(); var s = "";
  foreach (var p in new[]{ new Vector2(26.2f,332.68f), new Vector2(60.9f,332.65f), new Vector2(12.65f,328.9f), new Vector2(26.2f,330f)}) {
    var hs = Physics.RaycastAll(new Vector3(p.x, 40, p.y), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(3);
    s += p + ": " + string.Join(" ; ", hs.Select(h => $"{h.collider.transform.parent.name}/{h.collider.name} y{h.point.y:F2}")) + "\n";
  }
  var ta = Resources.Load<TextAsset>("Trafego/rotas_cidade"); s += "rotas_cidade len " + ta.text.Length + " cruz=" + (ta.text.Split(new[]{"\"bracos\""}, System.StringSplitOptions.None).Length - 1);
  return s;
} }

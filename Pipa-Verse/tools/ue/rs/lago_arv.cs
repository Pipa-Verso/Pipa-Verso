using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Floresta").GetComponents<MonoBehaviour>().First(m => m.GetType().Name == "FlorestaReelo");
  var ta = (TextAsset)c.GetType().GetField("Matrizes").GetValue(c); var b = ta.bytes; int p = 0, ruins = 0, tot = 0; var ex = "";
  Physics.SyncTransforms();
  while (p < b.Length) { int n = System.BitConverter.ToInt32(b, p); p += 4;
    for (int i = 0; i < n; i++) { float x = System.BitConverter.ToSingle(b, p + 3 * 4), z = System.BitConverter.ToSingle(b, p + 11 * 4); p += 64; tot++;
      var hs = Physics.RaycastAll(new Vector3(x, 300, z), Vector3.down, 600f, ~0, QueryTriggerInteraction.Ignore);
      if (hs.Any(h => (h.collider.name.StartsWith("Chao_lago") || h.collider.name.StartsWith("Chao_riacho")) && h.point.y < -0.15f || h.collider.name.StartsWith("Lago_agua"))) { ruins++; if (ex.Length < 200) ex += $"({x:F0},{z:F0}) "; } } }
  return $"árvores {tot}; sobre leito/água: {ruins} {ex}";
} }

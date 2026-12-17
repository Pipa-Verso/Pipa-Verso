// T25 rodada 2: SÓ LEITURA. Lista os objetos (renderers e colisores) na faixa da Rua Média que desce (x 28..104, z 296..338),
// com caminho, raiz do prefab e caixa, para calcular quem está apoiado na calçada/asfalto do R1 e precisa acompanhar a cota nova.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var sb = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture; int n = 0;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var b = r.bounds; if (b.center.x < 28 || b.center.x > 104 || b.center.z < 296 || b.center.z > 338) continue;
      if (b.size.x > 40 || b.size.z > 40) continue;
      var cam = Cam(r.transform); if (cam.Contains("LN_R1_Ruas")) continue;
      var raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(r.gameObject);
      sb.Append(cam).Append('\t').Append(raiz ? Cam(raiz.transform) : "").Append('\t')
        .Append(string.Format(ci, "{0:F3}\t{1:F3}\t{2:F3}\t{3:F3}\t{4:F3}\t{5:F3}", b.min.x, b.min.y, b.min.z, b.max.x, b.max.y, b.max.z)).Append('\t')
        .Append(string.Format(ci, "{0:F3}\t{1:F3}\t{2:F3}", r.transform.position.x, r.transform.position.y, r.transform.position.z)).Append('\n'); n++;
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/w2/objetos_zona.tsv", sb.ToString());
    return "objetos na zona: " + n;
  }
}

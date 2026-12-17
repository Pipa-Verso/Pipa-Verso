// T8 18/11: reimporta os 44 prefabs das pipas-modelo (limiar do LOD0 mudado no YAML) e confere os LODGroups.
using UnityEngine; using UnityEditor; using System.IO; using System.Linq; using System.Text;
public static class Script {
  public static string Run() {
    const string B = "Assets/PipaVerse/Resources/PipasModelos";
    var arqs = Directory.GetFiles("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/" + B, "*.prefab").Select(p => B + "/" + Path.GetFileName(p)).ToList();
    foreach (var a in arqs) AssetDatabase.ImportAsset(a, ImportAssetOptions.ForceUpdate);
    var sb = new StringBuilder(); int ok = 0;
    foreach (var a in arqs) {
      var pf = AssetDatabase.LoadAssetAtPath<GameObject>(a); var lg = pf != null ? pf.GetComponent<LODGroup>() : null;
      if (lg == null) { sb.Append(" SEM LODGroup " + a); continue; }
      var l = lg.GetLODs(); bool certo = l.Length == 3 && Mathf.Approximately(l[0].screenRelativeTransitionHeight, 0.5f) && Mathf.Approximately(l[1].screenRelativeTransitionHeight, 0.08f) && Mathf.Approximately(l[2].screenRelativeTransitionHeight, 0.002f) && l.All(x => x.renderers.Length > 0 && x.renderers.All(r => r != null));
      if (certo) ok++; else sb.Append(" ERRADO " + a + " " + string.Join("/", l.Select(x => x.screenRelativeTransitionHeight + ":" + x.renderers.Length)));
    }
    return $"prefabs {arqs.Count}, certos {ok}{sb}";
  }
}

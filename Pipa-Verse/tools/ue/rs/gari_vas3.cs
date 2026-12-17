using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var g = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(m => m.name.Contains("Gari varrendo"));
  var vp = g.GetComponent<PipaVerse.VarredorPraca>();
  var vas = (Transform)typeof(PipaVerse.VarredorPraca).GetField("vassoura", BindingFlags.Instance|BindingFlags.NonPublic).GetValue(vp);
  var s = $"vas {vas.name} ativo={vas.gameObject.activeInHierarchy} pos={vas.position} esc={vas.lossyScale} filhos={vas.childCount} pai={(vas.parent? vas.parent.name:"-")} layer={vas.gameObject.layer} | ";
  foreach (var r in vas.GetComponentsInChildren<Renderer>(true)) s += $"{r.name} {r.GetType().Name} on={r.enabled} mats={r.sharedMaterials.Length} m0={(r.sharedMaterials.Length>0 && r.sharedMaterials[0]? r.sharedMaterials[0].name+"/"+r.sharedMaterials[0].shader.name:"NULL")} bounds={r.bounds.size} vis={r.isVisible} | ";
  s += $"gari pos={g.transform.position} cam={Camera.main.transform.position}";
  return s; } }

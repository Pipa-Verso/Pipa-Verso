using UnityEngine; using System.Linq; using System.Text;
// 29/10 T31: SÓ LEITURA — giro, frente (+Z local) e caixa LOD0 dos prédios a trocar
public static class Script { public static string Run() { var sb = new StringBuilder(); var pai = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Centro/PrediosNovos");
  foreach (var n in "@ARG@".Split('|')) { var t = pai.Find("Predio_" + n); if (!t) { sb.Append("NAO " + n + ";"); continue; }
    var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => { for (var x = r.transform; x; x = x.parent) if (x.name == "LOD1") return false; return true; }).ToArray();
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); var f = t.rotation * Vector3.forward;
    sb.Append($"{n}|{t.eulerAngles.y:F1}|{f.x:F2}|{f.z:F2}|{b.min.x:F2}|{b.min.y:F2}|{b.min.z:F2}|{b.max.x:F2}|{b.max.y:F2}|{b.max.z:F2};"); }
  return sb.ToString(); } }

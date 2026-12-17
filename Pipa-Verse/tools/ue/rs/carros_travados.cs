using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora"; var sb = new System.Text.StringBuilder();
  var bf = BindingFlags.NonPublic | BindingFlags.Instance;
  foreach (var n in new[] { "Trafego_Chevette_54", "Trafego_Chevette_27" }) {
    var go = GameObject.Find("TrafegoCidade/" + n); if (!go) continue; var m = go.GetComponent<PipaVerse.Motorista>();
    var plano = (System.Collections.IList)typeof(PipaVerse.Motorista).GetField("plano", bf).GetValue(m);
    var a = m.Atual; var prox = plano.Count > 1 ? (PipaVerse.TrafegoCidade.Trecho)plano[1] : null;
    float parado = (float)typeof(PipaVerse.Motorista).GetField("parado", bf).GetValue(m); int noLib = (int)typeof(PipaVerse.Motorista).GetField("noLiberado", bf).GetValue(m);
    sb.Append($"{n} fwd{m.frenteV} id{m.GetInstanceID()} pos{m.pos} v{m.v:F1} s{m.s:F1}/{a?.L:F1} atual#{a?.id} conexao={a?.conexao} tipo={a?.tipo} classe={a?.classe} pare={a?.pare} pref={a?.preferencia} grupo={a?.grupo} noFim={a?.noFim} prox#{prox?.id} {prox?.tipo} parado{parado:F0} noLib{noLib} | "); }
  return sb.ToString(); } }

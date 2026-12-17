using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var s = "";
  foreach (var m in j.GetComponents<MonoBehaviour>()) { var n = m.GetType().Name; if (n == "CorpoAtivo" || n == "SensorImpactoMundo" || n == "QuedaAltura") { m.enabled = false; s += n + " off; "; } }
  var cj = GameObject.Find("CorpoAtivo_Jogador"); if (cj) { cj.SetActive(false); s += "CorpoAtivo_Jogador off; "; }
  return s;
} }

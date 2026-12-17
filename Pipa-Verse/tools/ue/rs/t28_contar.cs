using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var r = GameObject.Find("BichosDaMata"); if (r == null) return "sem BichosDaMata; hora=" + PipaVerse.CicloDiaNoite.Hora.ToString("0.0");
  var g = r.GetComponentsInChildren<Transform>().Where(t => t.parent == r.transform).GroupBy(t => t.name).Select(x => x.Key + "=" + x.Count() + " (ex " + x.First().position.ToString("0") + ")");
  return "hora=" + PipaVerse.CicloDiaNoite.Hora.ToString("0.0") + " | " + string.Join(" | ", g); } }

using UnityEngine; using System.Linq; using System.Text; using System.IO; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var centro = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform;
  for (int i = 1; i <= 12; i++) {
    var J = JObject.Parse(File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/elevador/unity/Torre_T" + i + ".json"));
    var raiz = centro.GetComponentsInChildren<Transform>(true).First(t => t.name == (string)J["raiz_nome"]);
    sb.AppendLine($"T{i} substitui [{string.Join(",", J["substitui"])}] filhos: " + string.Join(" | ", raiz.GetComponentsInChildren<Transform>(true).Where(t => t != raiz).Select(t => t.name + (t.gameObject.activeSelf ? "" : "(off)") + "<" + t.parent.name + ">")));
  }
  return sb.ToString();
} }

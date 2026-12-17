using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; 
  foreach (var m in Object.FindObjectsByType<PipaVerse.MotoristaVeiculo>(FindObjectsSortMode.None)) {
    var r = m.transform.Find("MotoristaGenies"); var av = m.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Hips");
    s += $"{m.name}: ativa={m.PoseAtiva} clipe={m.PoseClipe} q={m.PoseQuadro:F1} hips={(av != null ? (m.transform.InverseTransformPoint(av.position)).ToString("F2") : "sem")} v={m.GetComponent<PipaVerse.Motorista>().v:F1} | ";
  }
  return s == "" ? "nenhum motorista" : s;
} }

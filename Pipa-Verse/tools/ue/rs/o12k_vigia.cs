// o12k: vigia no Play — a cada 0,5 s olha TODOS os moradores com agenda; quem tem porta das casas da Vila (CasaNova_VilaPraca_*)
// no destino é acompanhado: muda de estado -> linha no Editor.log "[O12K vigia]". @ARG@ = ligar | ver
using UnityEngine; using System.Collections.Generic; using System.Text;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; string arg = "@ARG@";
  if (arg == "ligar") { var go = new GameObject("_O12KVigia"); go.hideFlags = HideFlags.HideAndDontSave; go.AddComponent<O12KVigia>(); return "vigia ligado"; }
  return System.AppDomain.CurrentDomain.GetData("o12k_vigia") as string ?? "sem dados";
} }
public class O12KVigia : MonoBehaviour {
  readonly Dictionary<PipaVerse.AgendaNpc, string> ult = new Dictionary<PipaVerse.AgendaNpc, string>();
  readonly HashSet<string> entraram = new HashSet<string>(), foram = new HashSet<string>(), sairam = new HashSet<string>();
  readonly Dictionary<PipaVerse.AgendaNpc, string> dentroDe = new Dictionary<PipaVerse.AgendaNpc, string>();
  float prox; int linhas;
  void Update() {
    if (Time.time < prox) return; prox = Time.time + 0.5f;
    foreach (var ag in Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None)) {
      var d = ag.Descricao; bool vila = d.Contains("VilaPraca");
      ult.TryGetValue(ag, out var antes);
      if (vila) foram.Add(ag.name + " -> " + d.Substring(d.IndexOf("CasaNova")));
      if (vila && ag.Escondido && !dentroDe.ContainsKey(ag)) { dentroDe[ag] = d.Substring(d.IndexOf("CasaNova")); entraram.Add(ag.name + " em " + dentroDe[ag] + $" (t={Time.time:F0})"); }
      if (!ag.Escondido && dentroDe.TryGetValue(ag, out var casa)) { sairam.Add(ag.name + " de " + casa + $" (t={Time.time:F0})"); dentroDe.Remove(ag); }
      if (d != antes && (vila || (antes != null && antes.Contains("VilaPraca")))) {
        int on = 0; foreach (var r in ag.GetComponentsInChildren<Renderer>()) if (r.enabled) on++;
        if (linhas++ < 400) Debug.Log($"[O12K vigia] t={Time.time:F1} {ag.name} '{antes}' -> '{d}' escondido={ag.Escondido} renderers={on} p={ag.transform.position:F1}");
      }
      ult[ag] = d;
    }
    var sb = new StringBuilder($"t={Time.time:F0} | foram para porta da Vila: {foram.Count} | entraram: {entraram.Count} | saíram depois: {sairam.Count} | dentro agora: {dentroDe.Count}\nENTRARAM: {string.Join("; ", entraram)}\nSAÍRAM: {string.Join("; ", sairam)}\nFORAM: {string.Join("; ", foram)}");
    System.AppDomain.CurrentDomain.SetData("o12k_vigia", sb.ToString());
  }
}

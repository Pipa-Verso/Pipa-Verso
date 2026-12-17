using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var alvo = new Vector3(-45.8f, 0.16f, 56f); var jog = Object.FindFirstObjectByType<Jogador>();
  string s = "";
  foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) {
    var p = alvo + d * 3f; bool livre = !Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
    bool caminho = !Physics.Linecast(alvo + Vector3.up * 1.2f, p + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore);
    s += $"{d}: livre={livre} vê={caminho}; ";
    if (livre && caminho && !s.Contains("FOI")) { jog.Teleportar(p); jog.transform.rotation = Quaternion.LookRotation(-d); s += "FOI "; }
  }
  return s; } }

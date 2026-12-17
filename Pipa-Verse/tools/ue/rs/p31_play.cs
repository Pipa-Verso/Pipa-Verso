// p31 (21/10/2026): ajudante do Play geral do coordenador. ARG: "pos x;y;z;yawGraus;pitch" | "cap nome" | "claro" | "hora H"
using UnityEngine; using System.Reflection; using System.Globalization;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
  static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador");
    if (ARG.StartsWith("pos ")) { var a = ARG.Substring(4).Split(';');
      var p = new Vector3(P(a[0]), P(a[1]), P(a[2]));
      if (Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * 0.03f;
      jog.Teleportar(p); float yaw = a.Length > 3 ? P(a[3]) : 0f; var fr = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
      jog.Virar(PipaVerse.Tri.YawDe(fr)); var rig = G(j, "rig"); rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(fr.x, -fr.z));
      if (a.Length > 4) rig.GetType().GetField("pitch", F).SetValue(rig, P(a[4]));
      return "jogador em " + p; }
    if (ARG.StartsWith("cap ")) { ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/play_geral/" + ARG.Substring(4) + ".png"); return "print " + ARG.Substring(4); }
    if (ARG == "claro") { typeof(PipaVerse.Jogo).GetField("emTransicao", F).SetValue(j, false); var e = G(j, "escurecer") as UnityEngine.UI.Image; if (e != null) e.gameObject.SetActive(false); return "tela clara"; }
    if (ARG.StartsWith("porta ")) { var a = ARG.Substring(6).Split(' '); int idx = int.Parse(a[1]); int k = 0;
      foreach (var pa in Object.FindObjectsByType<PipaVerse.PortaAutomatica>(FindObjectsSortMode.InstanceID)) {
        var nome = pa.transform.root.name + "/" + pa.name; string cam = pa.transform.name; Transform t = pa.transform; string full = "";
        for (var x = t; x != null; x = x.parent) full = x.name + "/" + full;
        if (full.IndexOf(a[0], System.StringComparison.OrdinalIgnoreCase) < 0) continue;
        if (k++ != idx) continue;
        var c = t.TransformPoint(pa.centroLocal); var fora = t.TransformPoint(pa.centroLocal + new Vector3(0, 0, 4f));
        if (Physics.Raycast(fora + Vector3.up * 3f, Vector3.down, out var h, 8f, ~0, QueryTriggerInteraction.Ignore)) fora = h.point + Vector3.up * 0.03f;
        jog.Teleportar(fora); var fr = (c - fora); fr.y = 0; fr.Normalize();
        jog.Virar(PipaVerse.Tri.YawDe(fr)); var rig = G(j, "rig"); rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(fr.x, -fr.z)); rig.GetType().GetField("pitch", F).SetValue(rig, 0.15f);
        PipaVerse.Jogo.DirTeste = fr;
        return "andando para " + full + " de " + fora + " porta " + c; }
      return "porta nao achada (" + k + ")"; }
    if (ARG.StartsWith("hora ")) { PipaVerse.CicloDiaNoite.DefinirHora(P(ARG.Substring(5))); return "hora " + PipaVerse.CicloDiaNoite.Hora; }
    if (ARG.StartsWith("andar ")) { var a = ARG.Substring(6).Split(';'); var d = new Vector3(P(a[0]), 0, P(a[1])).normalized; PipaVerse.Jogo.DirTeste = d; return "andando " + d + " de " + jog.transform.position; }
    if (ARG == "parar") { PipaVerse.Jogo.DirTeste = null; var hud = G(j, "hud"); var pt = hud != null ? (G(hud, "promptTxt") as UnityEngine.UI.Text) : null; return "parado em " + jog.transform.position + " prompt='" + (pt != null ? pt.text : "?") + "'"; }
    if (ARG.StartsWith("olhar ")) { var a = ARG.Substring(6).Split(';'); var rig = G(j, "rig"); rig.GetType().GetField("yaw", F).SetValue(rig, P(a[0]) * Mathf.Deg2Rad); rig.GetType().GetField("pitch", F).SetValue(rig, P(a[1])); return "olhar " + ARG + " jog " + jog.transform.position; }
    return "ARG?";
  }
}

// 29/10/2026 (agente cenário T03/T04/T07/T14/T25): foto no Play com a câmera PRINCIPAL num enquadramento fixo (sem câmera temporária, sem RenderTexture).
// ARG: "foto nome;px;py;pz;tx;ty;tz;fov" (desliga Jogo+CameraCinema só para o quadro) | "solta" (religa) | "ondo" (posição do jogador)
using UnityEngine; using System.Globalization; using System.Linq;
public static class Script {
  const string ARG = "@ARG@";
  static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var cam = Camera.main;
    var cc = cam.GetComponent("CameraCinema") as Behaviour;
    if (ARG.StartsWith("foto ")) { var a = ARG.Substring(5).Split(';');
      j.enabled = false; if (cc != null) cc.enabled = false;
      var p = new Vector3(P(a[1]), P(a[2]), P(a[3])); var t = new Vector3(P(a[4]), P(a[5]), P(a[6]));
      cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(t - p, Vector3.up)); if (a.Length > 7) cam.fieldOfView = P(a[7]);
      var ids = new System.Collections.Generic.List<string>();
      foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (cv.enabled && cv.isRootCanvas && cv.renderMode != RenderMode.WorldSpace) { cv.enabled = false; ids.Add(cv.GetInstanceID().ToString()); }
      if (ids.Count > 0) UnityEditor.SessionState.SetString("cen29_canvas", string.Join(",", ids));
      ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/play_29-10/" + a[0] + ".png");
      return "foto " + a[0] + " cam " + p + " hora " + PipaVerse.CicloDiaNoite.Hora.ToString("F2"); }
    if (ARG == "solta") { foreach (var id in UnityEditor.SessionState.GetString("cen29_canvas", "").Split(',')) { if (int.TryParse(id, out var k) && UnityEditor.EditorUtility.InstanceIDToObject(k) is Canvas cv) cv.enabled = true; } UnityEditor.SessionState.EraseString("cen29_canvas"); j.enabled = true; if (cc != null) cc.enabled = true; cam.fieldOfView = 60f; return "solto"; }
    if (ARG == "ondo") { var jog = j.GetType().GetField("jogador", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(j) as Component; return "jogador " + jog.transform.position.ToString("F3") + " fov " + cam.fieldOfView; }
    if (ARG.StartsWith("elev ")) { var pp = ARG.Substring(5).Split(' '); var nome = pp[0]; float avanco = pp.Length > 1 ? P(pp[1]) : 0f; var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", BF).GetValue(j);
      foreach (var e in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None)) { if (e.torre != nome) continue;
        var fr0 = e.terreo.centro - e.entrada; fr0.y = 0; fr0.Normalize(); var p = e.entrada + fr0 * avanco; if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * 0.03f;
        jog.Teleportar(p); var fr = e.terreo.centro - p; fr.y = 0; fr.Normalize(); jog.Virar(PipaVerse.Tri.YawDe(fr));
        var rig = j.GetType().GetField("rig", BF).GetValue(j); rig.GetType().GetField("yaw", BF).SetValue(rig, Mathf.Atan2(fr.x, -fr.z));
        PipaVerse.Jogo.DirTeste = fr; return "andando para a cabine " + nome + " de " + p + " alvo " + e.terreo.centro; }
      return "torre nao achada"; }
    if (ARG.StartsWith("dist ")) { var a = ARG.Substring(5).Split(';'); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var jog = (Component)j.GetType().GetField("jogador", BF).GetValue(j); var alvo = new Vector3(P(a[0]), P(a[1]), P(a[2])); var d = jog.transform.position - alvo; d.y = 0;
      PipaVerse.Jogo.DirTeste = null; return "jogador " + jog.transform.position.ToString("F3") + " dist_xz " + d.magnitude.ToString("F2"); }
    if (ARG.StartsWith("elevfim ")) { var nome = ARG.Substring(8); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var jog = (Component)j.GetType().GetField("jogador", BF).GetValue(j); PipaVerse.Jogo.DirTeste = null;
      foreach (var e in Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None)) { if (e.torre != nome) continue;
        var d = jog.transform.position - e.terreo.centro; d.y = 0; var d0 = e.entrada - e.terreo.centro; d0.y = 0;
        return nome + ": jogador " + jog.transform.position.ToString("F2") + " falta até o centro da cabine " + d.magnitude.ToString("F2") + " m (saiu de " + d0.magnitude.ToString("F2") + " m)"; }
      return "torre nao achada"; }
    if (ARG == "corpo") { var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var jog = (Component)j.GetType().GetField("jogador", BF).GetValue(j); var rs = jog.GetComponentsInChildren<Renderer>(true);
      var av = j.GetType().GetField("avatarJogador", BF)?.GetValue(j); var rig = j.GetType().GetField("rig", BF).GetValue(j);
      return "renderers=" + rs.Length + " ligados=" + rs.Count(r => r.enabled && r.gameObject.activeInHierarchy) + " avatar=" + (av == null ? "null" : av.GetType().GetProperty("Pronto")?.GetValue(av)) + " 1a pessoa=" + rig.GetType().GetField("primeiraPessoa", BF)?.GetValue(rig); }
    if (ARG == "terceira") { var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var rig = j.GetType().GetField("rig", BF).GetValue(j); var f = rig.GetType().GetField("primeiraPessoa", BF); f.SetValue(rig, false); return "terceira pessoa (1a=" + f.GetValue(rig) + ")"; }
    if (ARG.StartsWith("bike ")) { var a = ARG.Substring(5).Split(';'); var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
      var jog = (PipaVerse.Jogador)j.GetType().GetField("jogador", BF).GetValue(j); var ped = jog.GetComponent<PipaVerse.Pedalar>(); if (ped.Ativo) { jog.Teleportar(jog.transform.position + Vector3.up * 0.05f); Physics.SyncTransforms(); if (ped.Ativo) return "já montado (não desceu)"; }
      var p = new Vector3(P(a[0]), P(a[1]), P(a[2])); if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) p = h.point;
      float yaw = P(a[3]); var b = PipaVerse.Bicicleta.Todos.Where(x => !x.Montada).OrderBy(x => (x.transform.position - p).sqrMagnitude).FirstOrDefault(); if (b == null) return "sem bike";
      var de = b.transform.position; var rb = b.GetComponent<Rigidbody>(); b.transform.SetPositionAndRotation(p + Vector3.up * 0.02f, Quaternion.Euler(0, yaw, 0)); if (rb) { rb.position = b.transform.position; rb.rotation = b.transform.rotation; }
      var lado = Quaternion.Euler(0, yaw, 0) * Vector3.left * 0.7f; jog.Teleportar(p + lado + Vector3.up * 0.03f); Physics.SyncTransforms();
      PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null; PipaVerse.Pedalar.CorrerTeste = null;
      bool ok = ped.AlternarMontar(true); return "bike " + b.name + " trazida de " + de.ToString("F1") + " para " + p.ToString("F2") + " montar=" + ok; }
    if (ARG.StartsWith("pedal ")) { var a = ARG.Substring(6).Split(';'); PipaVerse.Pedalar.FrenteTeste = P(a[0]); PipaVerse.Pedalar.LadoTeste = P(a[1]); PipaVerse.Pedalar.CorrerTeste = a.Length > 2 && a[2] == "1";
      var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var jog = (Component)j.GetType().GetField("jogador", BF).GetValue(j);
      return "pedal " + ARG.Substring(6) + " de " + jog.transform.position.ToString("F2") + " ativo=" + jog.GetComponent<PipaVerse.Pedalar>().Ativo; }
    if (ARG == "pedalfim") { PipaVerse.Pedalar.FrenteTeste = 0f; PipaVerse.Pedalar.LadoTeste = 0f; PipaVerse.Pedalar.CorrerTeste = false;
      var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public; var jog = (Component)j.GetType().GetField("jogador", BF).GetValue(j);
      return "parou em " + jog.transform.position.ToString("F2") + " na bike=" + jog.GetComponent<PipaVerse.Pedalar>().Ativo; }
    if (ARG == "bikelivre") { PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null; PipaVerse.Pedalar.CorrerTeste = null; return "teclas de volta"; }
    if (ARG == "sol") { PipaVerse.GTA4.ClimaHorario.Definir(PipaVerse.GTA4.TipoClima.Ensolarado, 0f); return "sol"; }
    return "ARG?";
  }
}

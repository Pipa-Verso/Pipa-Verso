// Teste em Play das interações (VidaNpc): conversa com Seu Carlos, esbarrões no Malandro, cumprimento da Dona Lúcia.
// Registra balões, irritação, conversa, revide/fuga; fotos ScreenCapture. Log: tools/ue/fotos_luta/vida_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0; static int fase; static System.Text.StringBuilder log = new System.Text.StringBuilder(); static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/"; static string ult = ""; static int fotos;
  public static string Run() { if (!Application.isPlaying) return "fora do Play"; t0 = EditorApplication.timeSinceStartup; fase = 0; log.Clear(); fotos = 0; ult = ""; Application.runInBackground = true;
    EditorApplication.update -= T; EditorApplication.update += T; return "ok"; }
  static PipaVerse.Morador M(string n) => Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == n);
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(pasta + n + ".png", 2); log.AppendLine("  foto " + n); }
  static void Cam(Vector3 alvo, Vector3 de) { var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig; var d = alvo - de; d.y = 0; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.distancia = 3.2f; rig.pitch = -0.12f; }
  static void T() {
    if (!Application.isPlaying) { EditorApplication.update -= T; return; }
    double t = EditorApplication.timeSinceStartup - t0; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    // estado de todos os balões ativos
    string est = string.Join(" | ", Object.FindObjectsByType<PipaVerse.Balao>(FindObjectsSortMode.None).Where(b => b.gameObject.activeInHierarchy).Select(b => b.transform.parent.name + ": " + b.GetComponentInChildren<UnityEngine.UI.Text>().text));
    var vs = Object.FindObjectsByType<PipaVerse.VidaNpc>(FindObjectsSortMode.None);
    string vv = string.Join(" ", vs.Where(v => v.Irritacao > 0.01f || v.Conversando).Select(v => $"[{v.name} irr {v.Irritacao:F2}{(v.Conversando ? " conversa" : "")}{(v.GetComponent<PipaVerse.RevideNpc>() is PipaVerse.RevideNpc r && r.Ativo ? " REVIDE" : "")}]"));
    var linha = est + " " + vv; if (linha != ult) { log.AppendLine($"{t:F1}s fase{fase} {linha}"); ult = linha; }
    if (fase == 0) { log.AppendLine($"VidaNpc: {vs.Length}"); var c = M("Vendedor da loja de pipas"); if (!c) { fase = 9; return; }
      var p = c.transform.position + Tri(c) * 1.8f; j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(c.transform.position - p); Cam(c.transform.position, p + (p - c.transform.position).normalized * 0f + new Vector3(2, 0, 2)); fase = 1; t0 = EditorApplication.timeSinceStartup; }
    else if (fase == 1 && t > 6) { Foto("vida_conversa"); fase = 2; }
    else if (fase == 2 && t > 14) { var ma = M("Malandro da praça"); if (!ma) { fase = 5; return; } var p = ma.transform.position + new Vector3(6, 0, 0); j.Teleportar(p); fase = 3; t0 = EditorApplication.timeSinceStartup; }
    else if (fase == 3) { var ma = M("Malandro da praça"); var d = ma.transform.position - j.transform.position; d.y = 0; PipaVerse.Jogo.DirTeste = d.magnitude > 0.2f ? d.normalized : Vector3.forward; PipaVerse.Jogo.CorrerTeste = true; Cam(ma.transform.position, j.transform.position);
      if (d.magnitude < 0.5f || t > 3) { PipaVerse.Jogo.DirTeste = null; var p = ma.transform.position + new Vector3(6, 0, 0); j.Teleportar(p); t0 = EditorApplication.timeSinceStartup; fotos++; if (fotos == 2) Foto("vida_malandro"); if (fotos >= 4) fase = 4; } }
    else if (fase == 4 && t > 6) { Foto("vida_revide"); PipaVerse.Jogo.CorrerTeste = false; fase = 5; t0 = EditorApplication.timeSinceStartup; }
    else if (fase == 5) { var l = M("Moradora alegre"); if (!l) { fase = 9; return; } var p = l.transform.position + Tri(l) * 4f; j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(l.transform.position - p); Cam(l.transform.position, p + new Vector3(2, 0, 1)); fase = 6; t0 = EditorApplication.timeSinceStartup; }
    else if (fase == 6 && t > 3) { Foto("vida_lucia"); fase = 7; }
    else if (fase == 7 && t > 8) fase = 9;
    if (fase == 9) { EditorApplication.update -= T; PipaVerse.Jogo.DirTeste = null; System.IO.File.WriteAllText(pasta + "vida_log.txt", log.ToString()); }
  }
  static Vector3 Tri(PipaVerse.Morador m) => PipaVerse.Tri.Frente(m.Yaw);
}

// [08/10/2026] Teste em Play (#8 bater andando, #9 revide): entra no jogo (Continuar), põe o jogador a 7 m de um morador Genies,
// anda até ele socando (DirTeste), registra velocidade/congelado/peso das pernas no soco e o revide do morador (estado, distância,
// acerto no jogador). Fotos da câmera do jogo (ScreenCapture). Log: tools/ue/fotos_luta/andando_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0, tCena = -1; static int fase; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static PipaVerse.Morador npc; static string ult = ""; static int fotos;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    System.IO.Directory.CreateDirectory(pasta); t0 = EditorApplication.timeSinceStartup; fase = 0; log.Clear(); npc = null; ult = ""; fotos = 0; tCena = -1;
    Application.runInBackground = true;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    bool noMenu = j == null || Time.timeScale == 0f || !j.isActiveAndEnabled;
    if (demo != null) demo.GetType().GetMethod("ContinuarExplorando", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(demo, null);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    return "teste iniciado (entrou no jogo)";
  }
  static void Log(string m, string st, LogType tp) { if (tp == LogType.Exception || tp == LogType.Error) log.AppendLine("[" + tp + "] " + m + " " + st.Split('\n').FirstOrDefault()); }
  static void Foto(string n) { ScreenCapture.CaptureScreenshot(pasta + n + ".png", 2); log.AppendLine("   foto " + n); }
  static void Tick() {
    if (!EditorApplication.isPlaying) { Fim(); return; }
    double t = EditorApplication.timeSinceStartup - t0;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var g = j.GetComponent<PipaVerse.Golpes>(); var av = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (fase == 0 && t > 14) {
      // morador Genies pronto, a pé, mais perto do jogador
      npc = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)
        .Where(m => !m.NoBanco && !m.Parado && m.GetComponent<PipaVerse.Avatares.AvatarJogador>() is var a && a != null && a.Pronto)
        .OrderBy(m => (m.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (npc == null) { log.AppendLine("sem morador Genies"); Fim(); return; }
      npc.rotaPropria = true;   // para parado para o teste, na rua reta da Vila (lugar livre medido no 1º teste)
      npc.Reposicionar(new Vector3(-6.57f, 0.05f, 64.65f), PipaVerse.Tri.YawDe(Vector3.left));
      var dir = Vector3.left;
      var p = npc.transform.position + dir * 7f;
      j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(-dir);
      log.AppendLine($"{t:0.0}s morador {npc.name} em {npc.transform.position}; jogador em {p}");
      fase = 1; tCena = t;
    }
    if (fase >= 1) {
      double u = t - tCena;
      var d = npc.transform.position - j.transform.position; d.y = 0;
      // câmera do jogo de lado para a briga, a 3,4 m (só ajusta o rig do jogo; nenhuma câmera extra)
      var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public)?.GetValue(jogo) as PipaVerse.CameraRig;
      if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; var f = new Vector3(-dn.z, 0, dn.x); rig.yaw = Mathf.Atan2(f.x, -f.z); rig.distancia = 3.6f; rig.pitch = -0.30f; }
      if (fase == 1 && u > 1.0) { PipaVerse.Jogo.DirTeste = d.normalized; fase = 2; }
      if (fase == 2 && u > 1.8) { log.AppendLine($"{u:0.00} clique soco andando -> {g.Bater()} vel {j.speed:0.00}"); fase = 3; }
      if (fase == 3 && u > 2.2) { log.AppendLine($"{u:0.00} clique soco 2 -> {g.Bater()} vel {j.speed:0.00}"); fase = 4; }
      if (fase == 4 && d.magnitude < 1.1f) { PipaVerse.Jogo.DirTeste = null; log.AppendLine($"{u:0.00} chegou, para"); fase = 5; }
      if (fase == 5 && u > 0) { log.AppendLine($"{u:0.00} clique soco no morador -> {g.Bater()}"); fase = 6; }
      if (fase == 6 && u > 30) { Fim(); return; }
      var rev = npc.GetComponent<PipaVerse.RevideNpc>(); var rea = npc.GetComponent<PipaVerse.ReacaoNpc>();
      string est = $"jog[{(j.PoseCenaAtiva ? j.PoseClipe + " q" + Mathf.FloorToInt(j.PoseQuadro) : "livre")} congel={j.congelado} pernas={j.PesoPernas:0.0} apanha={g.Apanhando}] npc[reacao={(rea != null && rea.Ativo ? rea.Clipe : "-")} revide={(rev != null && rev.Ativo ? rev.Estado + " " + rev.PoseClipe : "-")}]";
      if (est != ult) { log.AppendLine($"{u:0.00} dist {d.magnitude:0.00} vel {j.speed:0.00} {est}"); ult = est;
        if (fotos < 14 && ((j.PoseCenaAtiva && j.PoseQuadro > 5 && j.PoseQuadro < 8) || est.Contains("revide=1") || est.Contains("revide=2") || est.Contains("apanha=True"))) Foto($"luta_{fotos++:00}"); }
      if (fotos < 14 && j.PoseCenaAtiva && j.PoseClipe.Contains("kb_") && Mathf.FloorToInt(j.PoseQuadro) == 6 && !ult.EndsWith("F")) { Foto($"luta_{fotos++:00}"); ult += "F"; }
    }
  }
  static void Fim() { EditorApplication.update -= Tick; Application.logMessageReceived -= Log; PipaVerse.Jogo.DirTeste = null; System.IO.File.WriteAllText(pasta + "andando_log.txt", log.ToString()); }
}

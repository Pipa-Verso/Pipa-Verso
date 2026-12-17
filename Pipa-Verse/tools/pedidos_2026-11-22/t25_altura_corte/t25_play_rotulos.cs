using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
// T25 (22/11/2026), em Play (cidade por setores, sem gravar, mundo livre): rótulos "NN m" sobre as pipas no céu.
// Leva o jogador perto da turma de empinadores mais cheia, solta a pipa dele, mira a câmera no céu e tira 2 fotos + medidas.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string EV = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t25_altura_corte/";
  static object G(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
  static PipaVerse.Jogo J; static PipaVerse.Jogador jog; static PipaVerse.CameraRig rig; static PipaVerse.Pipa minha; static PipaVerse.UI.MetrosPipa metros;
  static double t0; static int fase; static StringBuilder log = new StringBuilder();
  static Vector3 Anc(PipaVerse.Pipa p) => (Vector3)typeof(PipaVerse.Pipa).GetField("anchor", F).GetValue(p);
  static bool NoCeu(PipaVerse.Pipa p) => p.state == PipaVerse.EstadoPipa.Voando || p.state == PipaVerse.EstadoPipa.Recolhendo;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    J = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (J == null) return "sem Jogo";
    jog = (PipaVerse.Jogador)G(J, "jogador"); rig = (PipaVerse.CameraRig)G(J, "rig"); minha = (PipaVerse.Pipa)G(J, "pipa"); metros = (PipaVerse.UI.MetrosPipa)G(J, "metrosPipa");
    if (metros == null) return "sem metrosPipa (código novo não compilado?)";
    log.Clear();
    // turma mais cheia de pipas no céu (pipas a até 70 m umas das outras)
    var todas = PipaVerse.Pipa.Todas; PipaVerse.Pipa melhor = null; int mc = 0, noCeu = 0;
    for (int i = 0; i < todas.Count; i++) { var a = todas[i]; if (a == minha || !NoCeu(a)) continue; noCeu++; int c = 0;
      for (int k = 0; k < todas.Count; k++) { var b = todas[k]; if (b != a && NoCeu(b) && (b.position - a.position).sqrMagnitude < 70f * 70f) c++; }
      if (c > mc) { mc = c; melhor = a; } }
    log.AppendLine($"pipas no céu (sem a do jogador): {noCeu}; turma mais cheia: {mc + 1} em volta de '{melhor?.owner}'");
    if (melhor != null) {
      var an = Anc(melhor); var de = melhor.position - an; de.y = 0; de = de.sqrMagnitude > 1 ? de.normalized : Vector3.forward;
      var alvo = an - de * 8f;
      if (Physics.Raycast(alvo + Vector3.up * 40f, Vector3.down, out var h, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) alvo = h.point + Vector3.up * 0.05f;
      log.AppendLine($"jogador {jog.Posicao:F1} -> {alvo:F1} (atrás do posto de '{melhor.owner}')");
      jog.Teleportar(alvo);
    }
    t0 = EditorApplication.timeSinceStartup; fase = 0;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return log.ToString();
  }
  static void Mirar(Vector3 alvoMundo) {
    var cam = rig.camera.transform.position; var d = alvoMundo - cam; var dh = new Vector3(d.x, 0, d.z);
    rig.yaw = Mathf.Atan2(dh.x, -dh.z);
    rig.pitch = Mathf.Clamp(Mathf.Atan2(d.y, dh.magnitude) * 0.9f, -0.75f, 1.2f);
  }
  static Vector3 Centro(float raio) {
    Vector3 s = Vector3.zero; int n = 0; var p = jog.Posicao; var todas = PipaVerse.Pipa.Todas;
    for (int i = 0; i < todas.Count; i++) { var a = todas[i]; if (!NoCeu(a)) continue; var d = a.position - p; d.y = 0; if (d.magnitude < 120f) { s += a.position; n++; } }
    return n > 0 ? s / n : p + Vector3.up * 30f + Vector3.forward * 40f;
  }
  static string Medir(string nome) {
    var sb = new StringBuilder(); var cam = rig.camera; var todas = PipaVerse.Pipa.Todas; int vis = 0;
    sb.AppendLine($"--- {nome}: rótulos à mostra = {metros.Visiveis}");
    for (int i = 0; i < 64; i++) { var t = metros.TextoDe(i); if (t != null) { vis++; } }
    for (int i = 0; i < todas.Count; i++) { var a = todas[i]; if (!NoCeu(a)) continue; var sp = cam.WorldToScreenPoint(a.position); float d = Vector3.Distance(cam.transform.position, a.position);
      bool tela = sp.z > 0 && sp.x > 0 && sp.x < Screen.width && sp.y > 0 && sp.y < Screen.height;
      if (d < 200f) sb.AppendLine($"  {(a == minha ? "JOGADOR " : "")}{a.owner,-12} linha={a.lineLength,5:F1} m (rótulo \"{Mathf.RoundToInt(a.lineLength)} m\")  altura_pipa={a.position.y,6:F1}  dist_cam={d,5:F0} m  na_tela={tela}"); }
    return sb.ToString();
  }
  static long Aloc() {
    var cam = rig.camera; metros.Atualizar(cam, minha, true);
    long a = System.GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 300; i++) metros.Atualizar(cam, minha, true);
    return System.GC.GetAllocatedBytesForCurrentThread() - a;
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= Passo; return; }
    double t = EditorApplication.timeSinceStartup - t0;
    try {
      if (fase == 0 && t > 1) { fase = 1;
        if (!minha.InWorld) { minha.Lancar(jog.PosicaoMao()); typeof(PipaVerse.Jogo).GetField("empinando", F).SetValue(J, true); log.AppendLine("pipa do jogador solta"); } }
      if (fase >= 1 && fase < 3) Mirar(Centro(120f));
      if (fase >= 1 && fase < 3 && minha.Active && t < 22) minha.lineLength = Mathf.Min(minha.maxLine, minha.lineLength + 0.05f);   // dar linha devagar (a pipa sobe)
      if (fase == 1 && t > 5) { fase = 2; log.Append(Medir("foto 1 (céu da turma)")); ScreenCapture.CaptureScreenshot(EV + "rotulos_ceu_1.png", 1); }
      if (fase == 2 && t > 6) { fase = 3; }
      if (fase == 3) Mirar(minha.Active ? minha.position : Centro(120f));
      if (fase == 3 && t > 9) { fase = 4; log.Append(Medir("foto 2 (pipa do jogador)")); ScreenCapture.CaptureScreenshot(EV + "rotulos_ceu_2_jogador.png", 1); }
      if (fase == 4 && t > 10) { fase = 5;
        log.AppendLine($"alocação do MetrosPipa.Atualizar: {Aloc()} bytes em 300 chamadas (com {metros.Visiveis} rótulos)");
        log.AppendLine($"tela {Screen.width}x{Screen.height}  fps≈{1f / Mathf.Max(1e-4f, Time.smoothDeltaTime):F0}");
        System.IO.File.WriteAllText(EV + "rotulos_medidas.txt", log.ToString());
        EditorApplication.update -= Passo; }
    } catch (System.Exception e) { System.IO.File.WriteAllText(EV + "rotulos_erro.txt", e.ToString()); EditorApplication.update -= Passo; }
  }
}

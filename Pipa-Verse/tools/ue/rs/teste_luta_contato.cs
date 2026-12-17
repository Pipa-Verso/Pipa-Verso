// [09/10/2026] Teste em Play: contato real dos golpes (CorpoLuta) + objetos na briga (ObjetosNaBriga).
// 1) Dono da oficina (ao telefone): jogador a 1,6 m, soca; mede passo, distância ponta→rosto no impacto, acerto; depois o guardar
//    celular (estado 4, celular visível até o bolso) e os golpes dele no jogador (contato, jogador cambaleia).
// 2) Rapaz bebendo refrigerante: soca; a lata cai com física (posição/velocidade ao longo do tempo).
// Fotos da câmera do jogo (ScreenCapture). Log: tools/ue/fotos_luta/contato_log.txt
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  static double t0, tCena; static int fase; static string pasta = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/";
  static System.Text.StringBuilder log = new System.Text.StringBuilder(); static PipaVerse.Morador npc; static string ult = ""; static int fotos, socos;
  static GameObject lata; static double tLata; static double espera = 16; static double pausado; static string meuId; static double gravado;
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (SessionState.GetString("teste_luta_vivo", "") != "" && EditorApplication.timeSinceStartup - SessionState.GetFloat("teste_luta_t", 0f) < 150) return "já rodando";
    meuId = System.Guid.NewGuid().ToString(); SessionState.SetString("teste_luta_vivo", meuId); SessionState.SetFloat("teste_luta_t", (float)EditorApplication.timeSinceStartup);
    System.IO.Directory.CreateDirectory(pasta); t0 = EditorApplication.timeSinceStartup; fase = 0; pausado = 0; soltarEm = -1; log.Clear(); npc = null; ult = ""; fotos = 0; socos = 0; lata = null;
    Application.runInBackground = true;
    var demo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    espera = 1;
    try { if (demo != null && Time.timeScale == 0f) { demo.GetType().GetMethod("ContinuarExplorando", BF)?.Invoke(demo, null); espera = 16; } } catch { }
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    return "teste iniciado";
  }
  static void Log(string m, string st, LogType tp) { if (tp == LogType.Exception || tp == LogType.Error) log.AppendLine("[" + tp + "] " + m + " " + st.Split('\n').FirstOrDefault()); }
  // foto: congela o jogo (timeScale 0), fotografa a tela do Windows (foto_tela.ps1) e solta depois de 1,2 s reais
  static double soltarEm = -1;
  static void Foto(string n) {
    Time.timeScale = 0f; soltarEm = EditorApplication.timeSinceStartup + 1.2;
    var ps = new System.Diagnostics.ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"D:/Pipa Verse/Pipa-Verse/tools/ue/foto_tela.ps1\" \"" + pasta + n + ".png\"") { CreateNoWindow = true, UseShellExecute = false };
    System.Diagnostics.Process.Start(ps); log.AppendLine("   foto " + n); }
  static T F<T>(object o, string n) { var f = o.GetType().GetField(n, BF); return f != null ? (T)f.GetValue(o) : default; }
  static void Camera(PipaVerse.Jogador j, Vector3 alvo) {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var rig = jogo.GetType().GetField("rig", BF | BindingFlags.Public)?.GetValue(jogo) as PipaVerse.CameraRig;
    var d = alvo - j.transform.position; d.y = 0;
    if (rig != null && d.sqrMagnitude > 0.01f) { var dn = d.normalized; var f = new Vector3(-dn.z, 0, dn.x); rig.yaw = Mathf.Atan2(f.x, -f.z); rig.distancia = 3.2f; rig.pitch = -0.25f; }
  }
  static void Posicionar(PipaVerse.Jogador j, PipaVerse.Morador m, float dist) {
    var f = m.transform.forward; f.y = 0; f.Normalize();
    var p = m.transform.position + f * dist; j.Teleportar(p); j.facing = PipaVerse.Tri.YawDe(-f);
  }
  static void Tick() {
    if (SessionState.GetString("teste_luta_vivo", "") != meuId) { EditorApplication.update -= Tick; return; }   // outra cópia assumiu
    if (!EditorApplication.isPlaying) { log.AppendLine("SAIU DO PLAY"); Fim(); return; }
    if (EditorApplication.timeSinceStartup - gravado > 2) { gravado = EditorApplication.timeSinceStartup; System.IO.File.WriteAllText(pasta + "contato_log.txt", log.ToString()); }
    if (soltarEm > 0) { if (EditorApplication.timeSinceStartup < soltarEm) { t0 += 0; return; } Time.timeScale = 1f; soltarEm = -1; pausado += 1.2; }
    double t = EditorApplication.timeSinceStartup - t0 - pausado;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return;
    var g = j.GetComponent<PipaVerse.Golpes>();
    if (fase == 0 && t > espera && PipaVerse.CorpoLuta.Anim(j) != null && PipaVerse.CorpoLuta.Anim(j).GetComponentInParent<PipaVerse.PoseCalculadaGenies>() != null) {
      npc = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(m => m.name.Contains("ao telefone"));
      if (npc == null) { log.AppendLine("sem o Dono da oficina"); Fim(); return; }
      Posicionar(j, npc, 1.6f); log.AppendLine($"{t:0.0}s {npc.name} em {npc.transform.position}"); fase = 1; tCena = t;
    }
    if (npc == null) return;
    double u = t - tCena;
    var d = npc.transform.position - j.transform.position; d.y = 0;
    Camera(j, npc.transform.position);
    var rev = npc.GetComponent<PipaVerse.RevideNpc>(); var rea = npc.GetComponent<PipaVerse.ReacaoNpc>(); var ob = npc.GetComponent<PipaVerse.ObjetosNaBriga>();
    var gest = npc.GetComponent<PipaVerse.GestosNpc>(); var tel = npc.GetComponent<PipaVerse.Telefonando>();
    if (fase == 1 && u > 1.5) { log.AppendLine($"{u:0.00} SOCO {socos++} -> {g.Bater()} dist {d.magnitude:0.00} ang {Vector3.Angle(PipaVerse.Tri.Frente(j.facing), d):0} alvo {F<PipaVerse.Morador>(g, "alvo")?.name} temPonta {F<bool>(g, "temPonta")} jogPos {j.transform.position}"); fase = 2; }
    // golpe do jogador: no impacto, onde está a ponta em relação ao rosto do alvo
    if (j.PoseCenaAtiva && j.PoseClipe != null && j.PoseClipe.Contains("kb_") && !j.PoseClipe.Contains("guarda")) {
      var op = F<Transform>(g, "ossoPonta"); var aa = F<Animator>(g, "animAlvo"); bool tp = F<bool>(g, "temPonta"); var pf = F<Vector3>(g, "passoFeito");
      int q = Mathf.FloorToInt(j.PoseQuadro);
      if (op != null && aa != null && q >= 3 && q <= 10 && !ult.Contains("dq" + socos + "_" + q)) {
        ult += "dq" + socos + "_" + q;
        var hp = aa.GetBoneTransform(HumanBodyBones.Hips); var nk = aa.GetBoneTransform(HumanBodyBones.Neck);
        var fh = op.position; var ax = hp.position; float dh = Vector2.Distance(new Vector2(fh.x, fh.z), new Vector2(ax.x, ax.z));
        log.AppendLine($"      q{q} punho {fh:F2} (rel jog {Quaternion.Inverse(PipaVerse.Tri.Rot(j.facing)) * (fh - j.transform.position):F2}) quadrilNPC {ax:F2} pescoço {(nk != null ? nk.position.ToString("F2") : "SEM")} dist horiz punho→eixo {dh:0.00} | PoseRot fwd {(j.PoseRot * Vector3.forward):F2} dirNPC {d.normalized:F2}");
      }
      if (op != null && aa != null && (q == 5 || q == 6 || q == 7)) {
        var cab = aa.GetBoneTransform(HumanBodyBones.Head).position + Vector3.up * 0.07f;
        string k = $"jq{j.PoseClipe}{socos}_{q}";
        if (!ult.Contains(k)) { ult += k; log.AppendLine($"{u:0.00} {j.PoseClipe} q{q} ponta {op.name}→cabeça {(op.position - cab).magnitude:0.000} m | passo {pf.magnitude:0.00} m | centros {d.magnitude:0.00} m | temPonta {tp}");
          if (fotos < 30 && !ult.Contains("foto" + j.PoseClipe + socos)) { ult += "foto" + j.PoseClipe + socos; Foto($"contato_{fotos++:00}_soco_q{q}"); } }
      }
    }
    string est = $"jog[{(j.PoseCenaAtiva ? j.PoseClipe : "livre")} apanha={g.Apanhando}] npc[reacao={(rea != null && rea.Ativo ? rea.Clipe : "-")} revide={(rev != null && rev.Ativo ? rev.Estado + " " + rev.PoseClipe : "-")} cel={(ob != null ? ob.TemCelular.ToString() : "-")} tel={(tel != null ? tel.enabled.ToString() : "-")} forcarCel={(gest != null && gest.forcarCelular)}]";
    if (est != ult.Split('|').Last()) { log.AppendLine($"{u:0.00} dist {d.magnitude:0.00} jogP {j.transform.position:F2} npcP {npc.transform.position:F2} {est}"); ult = ult + "|" + est; if (ult.Length > 4000) ult = ult.Substring(3000); }
    // fases do guardar celular
    if (rev != null && rev.Ativo && rev.Estado == 4) {
      int q = Mathf.FloorToInt(rev.PoseQuadro);
      foreach (int qq in new[] { 2, 12, 22, 28, 40 }) if (q == qq && !ult.Contains("gq" + qq)) { ult += "gq" + qq; Foto($"contato_{fotos++:00}_guardar_q{qq}"); }
    }
    if (g.Apanhando && !ult.Contains("apanhouF")) { ult += "apanhouF"; Foto($"contato_{fotos++:00}_npc_acertou"); log.AppendLine($"{u:0.00} NPC ACERTOU o jogador (contato) dist {d.magnitude:0.00}"); }
    // continua batendo de vez em quando
    if (fase == 2 && u > 3.0 && !g.Ativo && (rea == null || !rea.Ativo) && socos < 4) { log.AppendLine($"{u:0.00} SOCO {socos++} -> {g.Bater()} dist {d.magnitude:0.00}"); }
    if (fase == 2 && u > 26) {
      // parte 2: rapaz bebendo
      // morador a pé, no chão, perto do Dono, com o gesto de beber (lata do gesto aprovado na mão)
      var r = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)
        .Where(m => m != npc && PipaVerse.CorpoLuta.Anim(m) != null && m.GetComponent<PipaVerse.GestosNpc>() != null && Mathf.Abs(m.transform.position.y - j.transform.position.y) < 0.5f && !m.NoBanco)
        .OrderBy(m => (m.transform.position - j.transform.position).sqrMagnitude).FirstOrDefault();
      if (r == null) { log.AppendLine("sem morador para a lata"); Fim(); return; }
      r.rotaPropria = true; r.Reposicionar(npc.transform.position + Vector3.right * 4f, PipaVerse.Tri.YawDe(npc.transform.forward));
      r.GetComponent<PipaVerse.GestosNpc>().Tocar(PipaVerse.GestosNpc.Gesto.Beber, 30f);
      rev?.Parar(); if (rev != null) Object.Destroy(rev);
      npc = r; Posicionar(j, npc, 1.2f); log.AppendLine($"   r em {r.transform.position:F2}, jogador em {j.transform.position:F2}"); log.AppendLine($"--- {npc.name} (gesto beber)"); fase = 3; tCena = t; socos = 0; ult = "";
    }
    if (fase == 3 && u > 2.5 && !g.Ativo) { bool b = g.Bater(); log.AppendLine($"{u:0.00} SOCO -> {b} dist {d.magnitude:0.00} alvo {F<PipaVerse.Morador>(g, "alvo")?.name}"); if (b) fase = 4; }
    if (fase == 4) {
      if (lata == null) { var rb = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetComponent<CapsuleCollider>() != null && b.mass < 0.5f && b.mass > 0.3f); if (rb != null) { lata = rb.gameObject; tLata = u; log.AppendLine($"{u:0.00} LATA solta: {lata.name} em {lata.transform.position}"); Foto($"contato_{fotos++:00}_lata_solta"); } }
      else { double tl = u - tLata; foreach (double m in new[] { 0.3, 0.7, 1.5, 3.0 }) if (tl >= m && !ult.Contains("L" + m)) { ult += "L" + m; var rb = lata.GetComponent<Rigidbody>(); log.AppendLine($"   lata t+{m}s pos {lata.transform.position} vel {rb.linearVelocity.magnitude:0.00} chão? {(Physics.Raycast(lata.transform.position, Vector3.down, 0.1f) ? "sim" : "não")}"); if (m == 0.7 || m == 3.0) Foto($"contato_{fotos++:00}_lata_{m}"); } }
      if (u > 9) { Fim(); return; }
    }
  }
  static void Fim() { Time.timeScale = 1f; SessionState.SetString("teste_luta_vivo", ""); EditorApplication.update -= Tick; Application.logMessageReceived -= Log; System.IO.File.WriteAllText(pasta + "contato_log.txt", log.ToString()); }
}

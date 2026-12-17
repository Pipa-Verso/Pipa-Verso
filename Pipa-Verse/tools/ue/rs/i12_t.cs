// Item 12 (11/11/2026): teste no Play das lojas de porta aberta. Comando em tools/ue/i12_cmd.txt (uma linha):
//  ir X Z YAW                     → leva o jogador (ConferirPor) e vira de frente para YAW graus (0 = olhando para −z, para dentro das lojas da Vila)
//  irp PONTO LX LZ                → idem num ponto local de Pontos/PONTO (frente do ponto = rua); fica de frente para dentro
//  andar X Z [vel]                → anda (CharacterController.Move, colisão de verdade) até X Z no chão, a vel m/s (1,4)
//  andarp PONTO LX LZ             → idem para um ponto local
//  foto NOME DIST PITCH YAW       → câmera do jogo (rig) e ScreenCapture em production/qa/evidence/lojas-portas-2026-11-11/NOME.png
//  e                              → aperta o E no interativo mais próximo (o mesmo que o jogo mostra)
//  fechar                         → fecha o inventário
//  estado                         → posição, loja, interativo mais próximo, inventário
using UnityEngine; using UnityEditor; using System.Reflection; using System.Globalization; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static double t0; static string foto; static Vector3 alvo; static float vel; static bool andando; static string fim = "";
  static float N(string s) => float.Parse(s, CultureInfo.InvariantCulture);
  static PipaVerse.Jogo J => Object.FindFirstObjectByType<PipaVerse.Jogo>();
  static T Campo<T>(object o, string n) => (T)o.GetType().GetField(n, F).GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/i12_cmd.txt").Trim().Split(' ');
    var j = J; var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var rig = Campo<PipaVerse.CameraRig>(j, "rig");
    switch (a[0]) {
      case "ir": case "irp": {
        Vector3 p; float yaw;
        if (a[0] == "ir") { p = new Vector3(N(a[1]), float.NaN, N(a[2])); yaw = N(a[3]); }
        else { var t = GameObject.Find("Pontos").transform.Find(a[1]); var w = t.TransformPoint(new Vector3(N(a[2]), 0f, N(a[3]))); p = new Vector3(w.x, float.NaN, w.z); var f = -t.forward; yaw = Mathf.Atan2(f.x, -f.z) * Mathf.Rad2Deg; }
        var r = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", F).Invoke(j, new object[] { p });
        var dir = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, -Mathf.Cos(yaw * Mathf.Deg2Rad));
        jog.Virar(PipaVerse.Tri.YawDe(dir)); rig.yaw = yaw * Mathf.Deg2Rad; rig.pitch = 0.15f;
        return $"ir {r} yaw {yaw:F0} | " + Estado(j, jog); }
      case "andar": case "andarp": {
        if (a[0] == "andar") alvo = new Vector3(N(a[1]), 0f, N(a[2]));
        else { var t = GameObject.Find("Pontos").transform.Find(a[1]); alvo = t.TransformPoint(new Vector3(N(a[2]), 0f, N(a[3]))); }
        vel = a.Length > (a[0] == "andar" ? 3 : 4) ? N(a[a[0] == "andar" ? 3 : 4]) : 1.4f;
        andando = true; fim = ""; t0 = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Andar; EditorApplication.update += Andar; return "andando até " + alvo.ToString("F2"); }
      case "fimandar": return (andando ? "ainda andando " : "parou ") + fim + " | " + Estado(j, jog);
      case "foto": {
        foto = a[1]; rig.distancia = N(a[2]); rig.pitch = N(a[3]); rig.yaw = N(a[4]) * Mathf.Deg2Rad; rig.primeiraPessoa = false;
        System.IO.Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lojas-portas-2026-11-11");
        t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Foto; EditorApplication.update += Foto; return "foto " + foto + " | " + Estado(j, jog); }
      case "e": { var i = PipaVerse.Demo.Interativos.MaisProximo(jog.Posicao); if (i == null) return "nenhum interativo perto | " + Estado(j, jog); i.aoInteragir?.Invoke(); return "E em '" + i.rotulo + "'"; }
      case "intro": { if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "RECUSADO: save gravando"; var est = Campo<object>(j, "estado"); est.GetType().GetField("introConcluida", F).SetValue(est, true); return "intro concluída SÓ na memória (sem gravar)"; }
      case "semcartao": { var hud = Campo<object>(j, "hud"); hud.GetType().GetField("EsconderInicio", F)?.SetValue(hud, true); j.GetType().GetField("everLocked", F).SetValue(j, true); var en = Campo<object>(j, "entrada"); en.GetType().GetField("recapturarMouse", F)?.SetValue(en, false); return "cartão de clique escondido (só para foto)"; }
      case "fimcartao": { var hud = Campo<object>(j, "hud"); hud.GetType().GetField("EsconderInicio", F)?.SetValue(hud, false); return "ok"; }
      case "fechar": { var inv = Campo<object>(j, "inventario"); inv.GetType().GetMethod("Fechar", F).Invoke(inv, null); return "fechado"; }
      default: return Estado(j, jog);
    }
  }
  static string Estado(PipaVerse.Jogo j, PipaVerse.Jogador jog) {
    var inv = Campo<object>(j, "inventario"); bool aberto = (bool)inv.GetType().GetProperty("Aberto", F).GetValue(inv);
    var i = PipaVerse.Demo.Interativos.MaisProximo(jog.Posicao);
    return $"pos {jog.Posicao.ToString("F2")} loja={Campo<string>(j, "interiorAtual") ?? "-"} dentroVitrine={PipaVerse.LojaVitrineRodas.JogadorDentro} E='{(i != null ? i.rotulo : "-")}' inventario={aberto} tela={Campo<object>(j, "tela")} dist={Campo<PipaVerse.CameraRig>(j, "rig").distancia:F2}";
  }
  static void Andar() {
    if (!Application.isPlaying) { EditorApplication.update -= Andar; andando = false; return; }
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cc = jog.cc;
    var p = jog.Posicao; var d = alvo - p; d.y = 0f;
    if (d.magnitude < 0.08f || EditorApplication.timeSinceStartup - t0 > 25) { EditorApplication.update -= Andar; andando = false; fim = d.magnitude < 0.08f ? "chegou" : "TEMPO (bloqueado?) faltam " + d.magnitude.ToString("F2") + " m"; return; }
    float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.005f, 0.05f);
    var passo = d.normalized * Mathf.Min(d.magnitude, vel * dt);
    jog.Virar(PipaVerse.Tri.YawDe(d.normalized));
    cc.Move(passo + Vector3.down * 0.02f);
  }
  static void Foto() {
    if (!Application.isPlaying || EditorApplication.timeSinceStartup - t0 < 1.5) return; EditorApplication.update -= Foto;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lojas-portas-2026-11-11/" + foto + ".png", 1);
  }
}

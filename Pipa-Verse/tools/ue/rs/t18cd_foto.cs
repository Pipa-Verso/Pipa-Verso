// 12/11/2026 agente t18 (cópia do NN_foto.cs) — foto EM PLAY com a câmera do jogo (sem câmera temporária, sem RenderTexture): põe o jogador no ponto,
// vira o jogador e a câmera do jogo (CameraRig.yaw/pitch) para a direção pedida e, 3 s depois, ScreenCapture da tela.
// Pedido em tools/agentes_12-11/t18_casas_distancia/foto_arg.txt: "<nome> <x> <y> <z> <direção em graus, 0 = norte −Z, 90 = +X> <pitch rad>"
using UnityEngine; using UnityEditor; using System.Globalization;
public static class Script {
  static double fim; static float yaw, pitch; static string arq; static Vector3 alvo;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    var ci = CultureInfo.InvariantCulture;
    var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/foto_arg.txt").Trim().Split(' ');
    alvo = new Vector3(float.Parse(a[1], ci), float.Parse(a[2], ci), float.Parse(a[3], ci));
    yaw = float.Parse(a[4], ci) * Mathf.Deg2Rad; pitch = float.Parse(a[5], ci);
    var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t18_casas_distancia/fotos/"; System.IO.Directory.CreateDirectory(dir);
    arq = dir + a[0] + ".png";
    var jog = PipaVerse.Jogador.Atual; if (!jog) return "ERRO: sem jogador";
    if (Physics.Raycast(alvo + Vector3.up * 4f, Vector3.down, out var h, 12f, ~0, QueryTriggerInteraction.Ignore)) alvo.y = h.point.y + 0.05f;
    // t18: se o jogador caiu na água (lago) num teste anterior, tira do nado/afundar antes (senão a pose de cena o segura lá)
    var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    jog.GetComponent<PipaVerse.Mergulho>()?.Cancelar();
    var af = jog.GetComponent<PipaVerse.Afundar>(); if (af) { af.GetType().GetField("ativo", BF)?.SetValue(af, false); af.GetType().GetField("saindo", BF)?.SetValue(af, -1f); }
    typeof(PipaVerse.Jogador).GetMethod("SairDaAgua", BF)?.Invoke(jog, null);
    jog.FimPoseCena(); jog.PesoCena = 1f; jog.congelado = false;
    jog.Teleportar(alvo);
    Virar();
    fim = EditorApplication.timeSinceStartup + 3.0;
    EditorApplication.update -= Passo; EditorApplication.update += Passo;
    return $"jogador em {alvo} dir={a[4]} -> {arq}";
  }
  static void Virar() {
    var jog = PipaVerse.Jogador.Atual; if (!jog) return;
    var frente = new Vector3(Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
    jog.transform.rotation = Quaternion.LookRotation(frente, Vector3.up);
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (!jogo) return;
    var f = typeof(PipaVerse.Jogo).GetField("rig", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    if (f?.GetValue(jogo) is PipaVerse.CameraRig rig) { rig.yaw = yaw; rig.pitch = pitch; }
  }
  static void Passo() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Passo; return; }
    Virar();
    if (EditorApplication.timeSinceStartup < fim) return;
    EditorApplication.update -= Passo;
    ScreenCapture.CaptureScreenshot(arq);
  }
}

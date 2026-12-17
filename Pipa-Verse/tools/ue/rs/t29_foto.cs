// T29: fotos de frente para o Banco_025 (4 guinadas da câmera) e manda um sentado levantar.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script {
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public;
  static double t0; static int k; static PipaVerse.CameraRig rig; static float y0; static string dir = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-22/t29_banco_npc/";
  static PipaVerse.AgendaNpc alvo; static string log = "";
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    rig = jogo.GetType().GetField("rig", BF).GetValue(jogo) as PipaVerse.CameraRig;
    var lc = PipaVerse.LugaresCidade.Instancia; var l = lc.lugares.First(x => x.nome == "Banco_025");
    j.Teleportar(l.chegada + l.olhar * 2.0f); j.facing = PipaVerse.Tri.YawDe(-l.olhar);
    var fF = typeof(PipaVerse.AgendaNpc).GetField("fase", BF); var fL = typeof(PipaVerse.AgendaNpc).GetField("lugar", BF);
    alvo = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).FirstOrDefault(a => a.Sentado && fL.GetValue(a) is PipaVerse.LugaresCidade.Lugar q && q.nome == "Banco_025");
    y0 = rig.yaw; t0 = EditorApplication.timeSinceStartup; k = 0; log = "sentado no 025: " + (alvo != null ? alvo.name : "nenhum");
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return log;
  }
  static void Tick() {
    if (!EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0; Cursor.lockState = CursorLockMode.Locked;
    rig.distancia = 2.4f; rig.pitch = -0.05f;
    int fase = (int)(t / 1.5); if (fase > 3) fase = 3;
    if (t < 6) rig.yaw = y0 + fase * Mathf.PI * 0.5f;
    if (t > 1.2 + k * 1.5 && k < 4) { ScreenCapture.CaptureScreenshot(dir + "frente_guinada" + k + ".png"); k++; }
    if (t > 7 && t < 7.1 && alvo != null) typeof(PipaVerse.AgendaNpc).GetField("tFim", BF).SetValue(alvo, Time.time);
    if (t > 40) EditorApplication.update -= Tick;
  }
}

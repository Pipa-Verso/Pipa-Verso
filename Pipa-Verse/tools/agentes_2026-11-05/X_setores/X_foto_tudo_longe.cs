// agente X: em Play, todas as células na versão distante (streaming parado) e foto do jogo, para ver se a versão distante desenha
using System.Reflection; using UnityEditor; using UnityEngine; using PipaVerse.Mundo;
public static class Script { static double t0; static string nome;
  public static string Run() {
    var arg = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/X_setores/X_foto_arg.txt").Trim().Split(' ');
    bool longe = arg[0] == "longe"; nome = arg[1];
    var ss = GameObject.Find("StreamingSetores"); if (ss) ss.GetComponent<StreamingSetores>().enabled = arg[0] == "stream";
    if (arg[0] != "stream") foreach (var s in Object.FindObjectsByType<SetorCidade>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) s.Mostrar(!longe, true);
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    var pe = new Vector3(4, 0, 62); if (Physics.Raycast(new Vector3(4, 400, 62), Vector3.down, out var h, 800, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) pe.y = h.point.y;
    j.Teleportar(pe + Vector3.up * 0.05f); var d = new Vector3(371, 0, 371) - pe; rig.yaw = Mathf.Atan2(d.x, -d.z); rig.pitch = 0.05f; rig.distancia = 5.5f;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick; return "ok " + longe;
  }
  static void Tick() { if (EditorApplication.timeSinceStartup - t0 < (nome.Contains("stream") ? 8.0 : 3.0)) return; EditorApplication.update -= Tick;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/setores-2026-11-05/" + nome + ".png"); }
}

// Foto da câmera do jogo (ScreenCapture 2x) com o rig: distância/inclinação/guinada dadas em tools/ue/foto_jogo.txt "dist pitch yawGraus [x z]".
using UnityEngine; using UnityEditor; using System.Reflection; using System.Globalization;
public static class Script { static double t0; static string nome;
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/foto_jogo.txt").Trim().Split(' ');
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var rig = jogo.GetType().GetField("rig", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(jogo) as PipaVerse.CameraRig;
    float F(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
    if (a.Length >= 6 && a[4] != "0") { var q = new Vector3(F(4), 300f, F(5)); float y = Physics.Raycast(q, Vector3.down, out var h, 600f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : 0f; j.Teleportar(new Vector3(F(4), y + 0.05f, F(5))); }
    nome = a.Length >= 7 ? a[6] : "foto_jogo";
    rig.distancia = F(0); rig.pitch = F(1); rig.yaw = F(2) * Mathf.Deg2Rad; rig.primeiraPessoa = false;
    t0 = EditorApplication.timeSinceStartup; EditorApplication.update -= Tick; EditorApplication.update += Tick; return "ok"; }
  static void Tick() { if (!Application.isPlaying || EditorApplication.timeSinceStartup - t0 < 2.0) return; EditorApplication.update -= Tick;
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_luta/" + nome + ".png", 2); } }

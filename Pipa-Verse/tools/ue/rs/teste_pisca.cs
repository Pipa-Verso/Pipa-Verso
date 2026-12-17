// 20/10/2026: teste de textura piscando (Eduardo). ARG "x;z;yaw;NOME": põe o jogador no chão em (x, z), vira a câmera do jogo
// para yaw (graus) e, depois de 3 s parado, tira 2 prints com 6 quadros de diferença (NOME_a.png e NOME_b.png em
// tools/otimiza/pisca/). Câmera e jogador parados: o que mudar entre as duas fotos está piscando.
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/otimiza/pisca/";
  static object G(object o, string n) => o.GetType().GetField(n, F).GetValue(o);
  static double t0; static int f0, passo; static string nome;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = ARG.Split(';'); var ci = System.Globalization.CultureInfo.InvariantCulture;
    float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci), yaw = float.Parse(a[2], ci); nome = a[3];
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador"); var rig = (PipaVerse.CameraRig)G(j, "rig");
    float y = 0f; if (Physics.Raycast(new Vector3(x, 300f, z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore)) y = h.point.y;
    jog.Teleportar(new Vector3(x, y + 0.1f, z)); rig.yaw = yaw * Mathf.Deg2Rad; rig.pitch = 0.05f;
    System.IO.Directory.CreateDirectory(DIR); t0 = EditorApplication.timeSinceStartup; passo = 0;
    EditorApplication.update -= T; EditorApplication.update += T; return $"jogador em ({x}, {y:F1}, {z}) olhando {yaw}°";
  }
  static void T() {
    if (!Application.isPlaying) { EditorApplication.update -= T; return; }
    if (passo == 0 && EditorApplication.timeSinceStartup - t0 > 3) { ScreenCapture.CaptureScreenshot(DIR + nome + "_a.png"); f0 = Time.frameCount; passo = 1; }
    else if (passo == 1 && Time.frameCount - f0 >= 6) { ScreenCapture.CaptureScreenshot(DIR + nome + "_b.png"); EditorApplication.update -= T; }
  }
}

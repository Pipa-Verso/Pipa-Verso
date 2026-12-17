// foto 3ª pessoa da pipa do jogador no ar (arg: nome do arquivo); espera 3 s com o piloto segurando a pipa
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static float t0; static EditorApplication.CallbackFunction cb; static CameraRig rig; static Pipa p;
  public static string ARG = "pipa_escolhida_no_ar"; static string medida = ""; static Jogador jog;
  public static string Run() {
    var j = Object.FindFirstObjectByType<Jogo>(); p = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(j);
    jog = Object.FindFirstObjectByType<Jogador>(); rig = (CameraRig)(typeof(Jogo).GetField("rig", F)?.GetValue(j));
    Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; t0 = Time.realtimeSinceStartup;
    if (cb != null) EditorApplication.update -= cb;
    cb = () => { if (rig != null) rig.primeiraPessoa = false;
      var cam = Camera.main; var vp = cam.WorldToViewportPoint(p.position); var pe = cam.WorldToViewportPoint(jog.transform.position); medida += $"{Time.realtimeSinceStartup - t0:0}s pipa({vp.x:0.00},{vp.y:0.00}) pés y={pe.y:0.00} alt={p.position.y - jog.transform.position.y:0} {p.state} | ";
      if (Time.realtimeSinceStartup - t0 >= 14f) { System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-08/lista5/play/foto_pipa.txt", medida + " FIM"); string n = $"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/{ARG}.png"; ScreenCapture.CaptureScreenshot(n); Jogo.PilotoTeste = false; EditorApplication.update -= cb; cb = null; } };
    EditorApplication.update += cb; return $"foto em 6 s; pipa {p.state} linha {p.lineLength:0}";
  }
}

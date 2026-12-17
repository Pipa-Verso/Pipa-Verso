using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/pulo_duplo/play/diag2.txt";
  static Jogador jog; static Planador pl; static float t0; static int f; static EditorApplication.CallbackFunction cb;
  public static string Run() { jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>(); t0 = Time.time; f = 0;
    var seg = typeof(PuloDuplo).GetField("segurando", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    System.IO.File.WriteAllText(ARQ, $"quadrosPlanar={PoseCalculadaGenies.Quadros("pose_planar")} quadrosPegar={PoseCalculadaGenies.Quadros("pose_pegar_pipa")}\n");
    Jogo.DirTeste = Vector3.zero; Jogo.PularTeste = true; Jogo.PularSegurandoTeste = false;
    if (cb != null) EditorApplication.update -= cb; cb = () => { float t = Time.time - t0; f++;
      if (f == 6) { Jogo.PularTeste = true; Jogo.PularSegurandoTeste = true; }
      System.IO.File.AppendAllText(ARQ, $"{t:0.00} y={jog.transform.position.y:0.00} chão={jog.grounded} usado={pl.puloDuplo.Usado} seg={seg.GetValue(pl.puloDuplo)} ativo={pl.Ativo}\n");
      if (t > 2f) { Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; EditorApplication.update -= cb; cb = null; } };
    EditorApplication.update += cb; return "ok"; } }

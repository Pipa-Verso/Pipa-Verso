using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/pulo_duplo/play/diag.txt";
  static Jogador jog; static Planador pl; static float t0; static int f; static EditorApplication.CallbackFunction cb;
  public static string Run() { jog = Object.FindFirstObjectByType<Jogador>(); pl = jog.GetComponent<Planador>(); t0 = Time.time; f = 0;
    System.IO.File.WriteAllText(ARQ, $"ultimaFala={Time.time - PipaVerse.Demo.Dialogo.UltimaFala:0.0} s atrás escalando={jog.Escalando} semPulo={jog.semPulo}\n");
    Jogo.DirTeste = Vector3.zero; Jogo.PularTeste = true; Jogo.PularSegurandoTeste = false;
    if (cb != null) EditorApplication.update -= cb; cb = P; EditorApplication.update += cb; return "ok"; }
  static void P() { float t = Time.time - t0; f++;
    if (f == 18) { Jogo.PularTeste = true; Jogo.PularSegurandoTeste = true; }
    System.IO.File.AppendAllText(ARQ, $"{t:0.00} f{f} y={jog.transform.position.y:0.00} chão={jog.grounded} usado={pl.puloDuplo.Usado} ativo={pl.Ativo} PularTeste={Jogo.PularTeste} fala={Time.time - PipaVerse.Demo.Dialogo.UltimaFala:0.0}\n");
    if (t > 2.5f) { Jogo.DirTeste = null; Jogo.PularSegurandoTeste = null; EditorApplication.update -= cb; cb = null; } }
}

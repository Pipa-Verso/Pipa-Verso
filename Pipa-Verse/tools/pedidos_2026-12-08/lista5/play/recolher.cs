// mede o recolher quadro a quadro: linha, linha solta, estado, dt do jogo
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-08/lista5/play/recolher.txt";
  static Pipa p; static Jogador jog; static float t0, l0, tf; static int passo; static EditorApplication.CallbackFunction cb;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  public static string Run() {
    var j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    System.IO.File.WriteAllText(ARQ, $"VelRecolher={p.VelRecolher} estado={p.state} linha={p.lineLength:0.0}\n"); t0 = Time.time; passo = 0;
    if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); typeof(Jogo).GetField("empinando", F).SetValue(j, true); }
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb; return "ok";
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
    float t = Time.time - t0;
    if (passo == 0) { Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; if (p.lineLength >= 30f || t > 40f) { Jogo.PilotoTeste = false; passo = 1; tf = t; l0 = p.lineLength; Jogo.RecolherSegurandoTeste = true; Jogo.ToqueEspacoTeste = true; Log("segurando Espaço"); } return; }
    float ls = (float)(Get(p, "linhaSolta") ?? -1f);
    Log($"dt={Time.deltaTime:0.000} linha={p.lineLength:0.00} solta={ls:0.00} estado={p.state} dist={Vector3.Distance(p.position, jog.PosicaoMao()):0.0}");
    if (t - tf >= 2.5f || p.state == EstadoPipa.Guardada) { Log($"MÉDIA {(l0 - p.lineLength) / (t - tf):0.0} m/s FIM"); Jogo.RecolherSegurandoTeste = null; EditorApplication.update -= cb; cb = null; }
  }
}

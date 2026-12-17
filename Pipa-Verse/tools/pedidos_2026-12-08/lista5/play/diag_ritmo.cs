// 09/12/2026: diagnóstico do puxão a 2 toques/s — para onde vai a força, quanto a linha corta
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-08/lista5/play/diag_ritmo.txt";
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} f{Time.frameCount - f0} {s}\n"); }
  static float t0, tf, prox, proxLog; static int f0, passo; static Jogo j; static Pipa p; static Jogador jog; static EditorApplication.CallbackFunction cb;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    System.IO.File.WriteAllText(ARQ, $"estado={p.state}\n"); t0 = Time.time; f0 = Time.frameCount; passo = 0; tf = 0;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb; return "diag instalado";
  }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    switch (passo) {
      case 0: Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; if (t >= 6f) { Jogo.PilotoTeste = false; tf = t; prox = t; proxLog = t; passo = 1; Log("2 toques/s"); } break;
      case 1: case 3:
        if (t >= prox && p.state == EstadoPipa.Voando) { Jogo.ToqueEspacoTeste = true; prox += passo == 1 ? 0.5f : 1f / 6f; }
        if (t >= proxLog) { proxLog += 0.25f; var a = p.Ancora; var r = (p.position - a).normalized; float el = Mathf.Asin(r.y) * Mathf.Rad2Deg;
          Log($"vel={p.velocity.magnitude:0.0} radial={Vector3.Dot(p.velocity, r):0.0} vy={p.velocity.y:0.0} el={el:0} heading={p.heading * Mathf.Rad2Deg:0} freq={p.frequenciaPuxoes:0.0} inst={(float)Get(p, "ritmoInst"):0.0} puxaoT={(float)Get(p, "puxaoT"):0.00} rate={p.lineRate:0.0} linha={p.lineLength:0.0} taut={p.taut:0.00}"); }
        if (t - tf >= 4f) { passo++; tf = t; } break;
      case 2: Jogo.PilotoTeste = true; if (t - tf >= 6f) { Jogo.PilotoTeste = false; tf = t; prox = t; proxLog = t; passo = 3; Log("6 toques/s"); } break;
      case 4: Jogo.PilotoTeste = true; Log("FIM"); EditorApplication.update -= cb; cb = null; break;
    }
  }
}

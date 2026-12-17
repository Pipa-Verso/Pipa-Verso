// 07/12/2026 (CQ item 3): o carretel gira (som) enquanto enrola a linha solta do chão. Pipa no ar (piloto até 30 m), 6 puxões no Espaço
// a 3/s, depois sem tocar: registra linhaSolta, RitmoEnrolarSolta e SomCarretel.VolumeGiro a cada 0,1 s. sai em sonda_som_solta.txt
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/sonda_som_solta.txt";
  static Jogo j; static Pipa p; static Jogador jog; static EditorApplication.CallbackFunction cb; static int fase, toques; static float t0, prox, maxVol, tSoltaFim; static int qEnrolando, qComSom;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  static string Est() { var e = (ControleEspacoPipa)Get(j, "espacoPipa"); return $"pipa={p.state} linha={p.lineLength:0.0} solta={p.linhaSolta:0.00} enrolando={p.RitmoEnrolarSolta:0.00}m/s giro={PipaVerse.Audio.SomCarretel.VolumeGiro:0.000} espaco={(e != null ? e.Estado.ToString() : "-")} carretelNoChao={(e != null && e.CarretelNoChao)}"; }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    Jogo.SoltarTeste = null; Jogo.PuxarTeste = null; Jogo.RecolherSegurandoTeste = null;
    if (p.state != EstadoPipa.Voando) { if (p.state == EstadoPipa.Perdida) p.Pegar(); else if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); typeof(Jogo).GetField("empinando", F).SetValue(j, true); }
    Jogo.AlvoPilotoTeste = null; Jogo.PilotoTeste = true;
    System.IO.File.WriteAllText(ARQ, ""); t0 = Time.time; fase = 0; toques = 0; maxVol = 0; qEnrolando = 0; qComSom = 0; prox = 0;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "sonda do som instalada: " + Est();
  }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    switch (fase) {
      case 0: if (p.state == EstadoPipa.Voando && p.lineLength >= 30f && p.taut > 0.5f || t > 60f) { Jogo.PilotoTeste = false; Log("NO AR: " + Est()); fase = 1; prox = t + 1f; } break;
      case 1: if (t >= prox) { Jogo.ToqueEspacoTeste = true; toques++; prox = t + 1f / 3f; if (toques >= 6) { fase = 2; prox = t + 0.1f; Log("6 PUXÕES: " + Est()); } } break;
      case 2:
        if (t >= prox) { prox = t + 0.1f; Log(Est()); }
        if (p.RitmoEnrolarSolta > 0.01f) { qEnrolando++; if (PipaVerse.Audio.SomCarretel.VolumeGiro > 0f) qComSom++; maxVol = Mathf.Max(maxVol, PipaVerse.Audio.SomCarretel.VolumeGiro); tSoltaFim = t; }
        if (p.linhaSolta <= 0f && qEnrolando > 0 && t > tSoltaFim + 1f || t > 40f) { Log($"FIM quadros enrolando a solta={qEnrolando} com som={qComSom} volumeMax={maxVol:0.000} | " + Est()); EditorApplication.update -= cb; cb = null; }
        break;
    }
  }
}

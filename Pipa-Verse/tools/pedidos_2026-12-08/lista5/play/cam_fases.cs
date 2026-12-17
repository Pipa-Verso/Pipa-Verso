// câmera 3ª pessoa por fase: subir com o piloto 10 s, desbicar 2 s, puxão 6/s 3 s — conta quadros com pipa fora e onde
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-08/lista5/play/cam_fases.txt";
  static Jogo j; static Pipa p; static Jogador jog; static CameraRig rig; static float t0, prox; static int fase; static int[] n = new int[4], fora = new int[4]; static string ex = "";
  static EditorApplication.CallbackFunction cb;
  public static string Run() {
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)typeof(Jogo).GetField("pipa", F).GetValue(j); rig = (CameraRig)typeof(Jogo).GetField("rig", F).GetValue(j);
    if (p.state != EstadoPipa.Voando) { if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); typeof(Jogo).GetField("empinando", F).SetValue(j, true); }
    System.IO.File.WriteAllText(ARQ, ""); t0 = Time.time; fase = 0; if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb; return "ok";
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
    rig.primeiraPessoa = false; float t = Time.time - t0;
    if (p.state == EstadoPipa.Voando) { var vp = Camera.main.WorldToViewportPoint(p.position); n[fase]++;
      if (vp.z < 0 || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) { fora[fase]++; if (ex.Length < 900) ex += $"f{fase} t{t:0.0} vp({vp.x:0.00},{vp.y:0.00},{vp.z:0}) alt={p.position.y - jog.transform.position.y:0.0} dist={rig.DistPipa3P:0.0}; "; } }
    if (fase == 0) { Jogo.PilotoTeste = true; Jogo.AlvoPilotoTeste = null; if (t > 12f) { Jogo.PilotoTeste = false; JogoBaixar(true); fase = 1; prox = t; } }
    else if (fase == 1) { if (t > prox + 2f) { JogoBaixar(false); Jogo.PilotoTeste = true; fase = 2; prox = t; } }
    else if (fase == 2) { if (t > prox + 6f) { Jogo.PilotoTeste = false; fase = 3; prox = t; } }
    else if (fase == 3) { if (Time.frameCount % 2 == 0 && p.state == EstadoPipa.Voando) Jogo.ToqueEspacoTeste = true; if (t > prox + 3f) {
        System.IO.File.WriteAllText(ARQ, $"subindo {fora[0]}/{n[0]} | desbicar {fora[1]}/{n[1]} | recuperar {fora[2]}/{n[2]} | puxão {fora[3]}/{n[3]} quadros fora\n{ex}\nFIM"); EditorApplication.update -= cb; cb = null; } }
  }
  static void JogoBaixar(bool v) { var f = typeof(Jogo).GetField("BaixarTeste", BindingFlags.Static | BindingFlags.Public); f.SetValue(null, v); }
}

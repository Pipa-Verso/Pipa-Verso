// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. Quem tem o grafo em GameTime e o tempo do clipe NÃO anda (Empinador_Bento 2: t = 0,000 sempre)?
// Lê o tempo de todos os Personagem com grafo válido agora e 20 quadros depois. → tempo_gt.txt
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora"; Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo"; }
  static IEnumerator L() { var fG = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance); var fQ = typeof(PipaVerse.Personagem).GetField("quadroGrafo", BindingFlags.NonPublic | BindingFlags.Instance);
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.isActiveAndEnabled && ((PlayableGraph)fG.GetValue(p)).IsValid()).ToList();
    var t0 = ps.ToDictionary(p => p, p => (p.Tempo, p.ClipeReal, ((PlayableGraph)fG.GetValue(p)).GetTimeUpdateMode()));
    for (int i = 0; i < 20; i++) yield return null;
    var sb = new StringBuilder(); int gtOk = 0, gtParado = 0, man = 0;
    foreach (var p in ps) { if (p == null) continue; var g = (PlayableGraph)fG.GetValue(p); if (!g.IsValid()) continue; var m = g.GetTimeUpdateMode(); var a = t0[p];
      bool anda = Mathf.Abs(p.Tempo - a.Item1) > 1e-4f || p.ClipeReal != a.Item2;
      if (m == DirectorUpdateMode.Manual) { man++; continue; }
      if (anda) gtOk++; else { gtParado++; sb.AppendLine($"  PARADO {p.name}: modo {a.Item3}→{m} clip {p.ClipeReal} t {a.Item1:0.000}→{p.Tempo:0.000} tocando={g.IsPlaying()} quadroGrafo={fQ.GetValue(p)} dist={(p.transform.position - Camera.main.transform.position).magnitude:0}"); } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/tempo_gt.txt", $"{System.DateTime.Now:HH:mm:ss} quadro {Time.frameCount}: GameTime com o tempo andando {gtOk}, GameTime PARADO {gtParado}, Manual {man}\n" + sb); } }

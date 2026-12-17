// 26/11/2026 (P04 SOLA DO APOIO): custo MEDIDO por quadro do ajuste dos pés dos NPCs, sem mexer no código do jogo. "v6d_agora atual" = rótulo.
// Usa o ProfilerRecorder nos marcadores que o Unity expõe cujo nome contém ScriptRunBehaviourLateUpdate / LateBehaviourUpdate (o total dos
// LateUpdate dos scripts) e PesNoChaoNpc / SolaDepoisDeTudo / PoseCalculadaGenies (se existirem). Três condições, 90 quadros cada, na ordem:
//   A) como o jogo está, faixa inteira da sola até 20 m (SOLA_PERTO_M = 20);   B) faixa para todos (SOLA_PERTO_M = 60);
//   C) todos os PesNoChaoNpc DESLIGADOS (enabled = false) só durante a medida — religados no fim, e SOLA_PERTO_M volta a 20.
// O custo por quadro do ajuste dos pés é (A − C) e (B − C) no marcador total. Também grava quantas amostras por quadro cada marcador teve
// (chamadas) e quantos PesNoChaoNpc estavam ligados. Grava medidas/custo_real_<rótulo>.txt. Só no Play de teste; não grava arquivo do jogo.
using UnityEngine; using UnityEditor; using Unity.Profiling; using Unity.Profiling.LowLevel.Unsafe; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { const string ARG = "v6d_agora atual";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly string[] CHAVES = { "ScriptRunBehaviourLateUpdate", "LateBehaviourUpdate", "PesNoChaoNpc", "SolaDepoisDeTudo", "PoseCalculadaGenies" };
  static List<ProfilerRecorder> recs; static List<string> nomes; static double[,] ns; static long[,] hits; static int fase, q, espera, ultimo, npcs; static string id, rot;
  static List<PipaVerse.Avatares.PesNoChaoNpc> desligados; static bool soAtual; static float solaAntes;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var args = ARG.Trim().Split(' '); rot = args[0]; soAtual = args.Length > 1 && args[1] == "atual"; solaAntes = PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M; recs = new List<ProfilerRecorder>(); nomes = new List<string>();
    var hs = new List<ProfilerRecorderHandle>(); ProfilerRecorderHandle.GetAvailable(hs);
    foreach (var h in hs) { var d = ProfilerRecorderHandle.GetDescription(h); if (!CHAVES.Any(c => d.Name.Contains(c)) || nomes.Contains(d.Name) || nomes.Count >= 12) continue;
      nomes.Add(d.Name); recs.Add(new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame)); }
    if (recs.Count == 0) return "custo real " + rot + ": o Unity não expõe nenhum marcador com " + string.Join("/", CHAVES) + " (" + hs.Count + " marcadores disponíveis): sem medida";
    foreach (var r in recs) r.Start();
    ns = new double[3, recs.Count]; hits = new long[3, recs.Count]; fase = 0; q = 0; espera = 45; ultimo = Time.frameCount; desligados = null;
    if (!soAtual) PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = 20f; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_custo_real", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "custo real " + rot + ": medindo 3 × 90 quadros; marcadores: " + string.Join(", ", nomes);
  }
  static void Religar() { if (desligados != null) foreach (var p in desligados) if (p != null) p.enabled = true; desligados = null; PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = soAtual ? solaAntes : 20f; }
  static void Tick() {
    if (SessionState.GetString("p04_custo_real", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; Religar(); if (recs != null) foreach (var r in recs) r.Dispose(); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (espera > 0) { espera--; return; }
    for (int i = 0; i < recs.Count; i++) { if (!recs[i].Valid || recs[i].Count == 0) continue; var s = recs[i].GetSample(recs[i].Count - 1); ns[fase, i] += s.Value; hits[fase, i] += s.Count; }
    if (++q < 90) return;
    q = 0; fase++; if (soAtual && fase == 1) fase = 2;   // modo "atual": so o estado de agora (A) e os pes desligados (C)
    if (fase == 1) { PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = 60f; espera = 45; return; }
    if (fase == 2) { desligados = Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None).Where(p => p != null && p.enabled).ToList(); npcs = desligados.Count(p => p.isActiveAndEnabled); foreach (var p in desligados) p.enabled = false; espera = 10; return; }
    EditorApplication.update -= Tick; Religar(); var ci = CultureInfo.InvariantCulture; string[] F = { "A faixa até 20 m", "B faixa para todos", "C pés DESLIGADOS" };
    var sb = new System.Text.StringBuilder(string.Format(ci, "CUSTO REAL {0} (ProfilerRecorder, 90 quadros por condição, {1} PesNoChaoNpc ligados):", rot, npcs));
    for (int i = 0; i < recs.Count; i++) { sb.Append(" [" + nomes[i] + "]"); for (int f = 0; f < 3; f++) sb.Append(string.Format(ci, " {0}: {1:F3} ms/quadro, {2:F1} amostras/quadro;", F[f], ns[f, i] / 90.0 / 1e6, hits[f, i] / 90.0));
      sb.Append(string.Format(ci, " => A−C {0:F3} ms, B−C {1:F3} ms por quadro.", (ns[0, i] - ns[2, i]) / 90.0 / 1e6, (ns[1, i] - ns[2, i]) / 90.0 / 1e6)); }
    System.IO.File.WriteAllText(PASTA + "custo_real_" + rot + ".txt", sb.ToString()); foreach (var r in recs) r.Dispose();
  }
}

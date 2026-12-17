// 22/11/2026 (T23): só leitura — confere que o código novo compilou (membros do T23 existem)
public static class Script { public static string Run() {
  var g = typeof(PipaVerse.Golpes); var c = typeof(PipaVerse.CorpoLuta); var p = typeof(PipaVerse.PoseCalculadaGenies);
  return $"PISAO_CHAO={g.GetField("PISAO_CHAO") != null} FolgaMalha={g.GetProperty("FolgaMalha") != null} PassoNoChao={c.GetMethod("PassoNoChao") != null} MalhaPeNoQuadro={p.GetMethod("MalhaPeNoQuadro") != null} pisão no Resources={UnityEngine.Resources.Load<UnityEngine.TextAsset>("pose_kb_pisao_chao") != null}";
} }

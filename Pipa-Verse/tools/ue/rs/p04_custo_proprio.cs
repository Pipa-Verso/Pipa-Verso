// 26/11/2026 (P04 SOLA DO APOIO v6e): custo MEDIDO do ajuste dos pés pelo cronômetro do próprio PesNoChaoNpc (MedirCusto/TicksPes), parte por
// parte, no mesmo Play. "@ARG@" = rótulo. Para cada configuração (base, A, B, C, D, E, todas): liga só aquela parte, espera 20 quadros,
// zera, mede 60 quadros e grava em medidas/custo_proprio_<rótulo>.txt uma linha "PARTE=<p>; ms=<ms por quadro>; contas=<contas da sola por
// quadro>; chamadas=<entradas por quadro>; npcs=<PesNoChaoNpc ligados>". No fim volta para a base e desliga o cronômetro. Não grava arquivo do jogo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Globalization;
public static class Script { const string ARG = "@ARG@";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly string[] PARTES = { "base", "A", "B", "C", "D", "E", "G", "todas" };
  static int fase, q, espera, ultimo; static string id, rot; static System.Text.StringBuilder sb; static System.Type T; static FieldInfo fMedir, fTicks, fCham, fFolga;
  static void Ligar(string p) { bool todas = p == "todas";
    foreach (var kv in new[] { ("B", "UmaContaPorQuadro"), ("C", "DescerNoFinal"), ("D", "ContornoDoPe"), ("E", "LevantarNoDegrau"), ("G", "PernaSobeNaBorda") }) { var f = T.GetField(kv.Item2, BindingFlags.Public | BindingFlags.Static); if (f != null) f.SetValue(null, todas || p == kv.Item1); }
    PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = (todas || p == "A") ? 60f : 20f; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    T = typeof(PipaVerse.Avatares.PesNoChaoNpc); const BindingFlags B = BindingFlags.Public | BindingFlags.Static;
    fMedir = T.GetField("MedirCusto", B); fTicks = T.GetField("TicksPes", B); fCham = T.GetField("ChamadasPes", B); fFolga = T.GetField("ChamadasFolga", B);
    if (fMedir == null || fTicks == null) return "custo próprio: o jogo não tem o cronômetro (v6e não aplicada)";
    rot = ARG.Trim(); sb = new System.Text.StringBuilder(); fase = 0; q = 0; espera = 32;   /* a faixa da sola e relida a cada 0,5 s */ ultimo = Time.frameCount; Ligar(PARTES[0]); fMedir.SetValue(null, true);
    id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_custo_proprio", id); EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return "custo próprio " + rot + ": 7 configurações × 60 quadros";
  }
  static void Zerar() { fTicks.SetValue(null, 0L); if (fCham != null) fCham.SetValue(null, 0); if (fFolga != null) fFolga.SetValue(null, 0); }
  static void Tick() {
    if (SessionState.GetString("p04_custo_proprio", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; if (fMedir != null) fMedir.SetValue(null, false); return; }
    if (Time.frameCount == ultimo) return; ultimo = Time.frameCount;
    if (espera > 0) { if (--espera == 0) Zerar(); return; }
    if (++q < 40) return;
    var ci = CultureInfo.InvariantCulture; double ms = (long)fTicks.GetValue(null) * 1000.0 / System.Diagnostics.Stopwatch.Frequency / 40.0;
    int npcs = Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None).Count(p => p != null && p.isActiveAndEnabled);
    sb.Append(string.Format(ci, "PARTE={0}; ms={1:F3}; contas={2:F1}; chamadas={3:F1}; npcs={4}\n", PARTES[fase], ms, fFolga != null ? (int)fFolga.GetValue(null) / 40.0 : 0, fCham != null ? (int)fCham.GetValue(null) / 40.0 : 0, npcs));
    q = 0; fase++;
    if (fase < PARTES.Length) { Ligar(PARTES[fase]); espera = 32; return; }
    EditorApplication.update -= Tick; Ligar("base"); fMedir.SetValue(null, false); System.IO.File.WriteAllText(PASTA + "custo_proprio_" + rot + ".txt", sb.ToString());
  }
}

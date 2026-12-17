// 09/12/2026 (CQ): Praça do Vento — jogador DE FATO na praça (posição no log), câmera do jogo virada para as pipas da praça; mede só as
// pipas DENTRO da câmera: passeio lateral por pipa (mediana), quadros congelados (parada), modo/manobra do cérebro. Fase 1: cérebro
// 40 s (print); fase 2: pipa do jogador no ar 40 s (print, atacantes). Grava diag_praca.txt.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq; using System.Collections.Generic; using PipaVerse; using PipaVerse.Demo;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-09/npcs_vivos/play/diag_praca.txt";
  const string EV = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/npcs_vivos_2026-12-09/";
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) => o?.GetType().GetField(n, F)?.GetValue(o);
  class Med { public int vis, par, tot; public float xmin = 1e9f, xmax = -1e9f, ymin = 1e9f, ymax = -1e9f; public Dictionary<string, int> modos = new Dictionary<string, int>(); public string nome; }
  static Missao mis; static Jogador jog; static Vento vt; static Jogo jogo; static EditorApplication.CallbackFunction cb;
  static int fase; static double t0; static bool foto; static Dictionary<Pipa, Med> med = new Dictionary<Pipa, Med>(); static int maxJ, somaJ, amostras, cruz;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, s + "\n"); }
  static List<object> Lista() => ((System.Collections.IEnumerable)G(mis, "praca_")).Cast<object>().ToList();
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true; mis = Object.FindFirstObjectByType<Missao>(); jog = mis.jogador; vt = mis.vento; jogo = Object.FindFirstObjectByType<Jogo>();
    var cc = jog.GetComponent<CharacterController>(); cc.enabled = false; jog.transform.position = new Vector3(743f, 0.54f, 14f); cc.enabled = true;
    System.IO.File.WriteAllText(ARQ, $"jogador da Missao levado a {jog.transform.position}; CerebroEmpinador.Ligado={CerebroEmpinador.Ligado}\n");
    fase = 0; t0 = EditorApplication.timeSinceStartup + 25.0; med.Clear(); foto = false;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb; return "instalado";
  }
  static void Passo() {
    if (!Application.isPlaying) { EditorApplication.update -= cb; return; }
    var lista = Lista().Where(e => (int)G(e, "grupo") == 0).ToList();
    // câmera do jogo virada para o centro das pipas da praça no ar
    var noAr = lista.Select(e => (Pipa)G(e, "kite")).Where(k => k.state == EstadoPipa.Voando).ToList();
    var rig = (CameraRig)G(jogo, "rig");
    if (noAr.Count > 0 && rig != null) { var c = noAr.Aggregate(Vector3.zero, (a, k) => a + k.position) / noAr.Count; var d = c - jog.transform.position; rig.yaw = Tri.YawDe(new Vector3(d.x, 0, d.z)); rig.pitch = 0.35f; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (t < 0) return;
    if (t < 0.05) Log($"fase {fase}: jogador em {jog.transform.position}, pipas da praça no ar {noAr.Count}/{lista.Count}");
    var cam = Camera.main; var W = vt.DirecaoBase(); var L = Vector3.Cross(Vector3.up, W).normalized; var pj = mis.pipaJogador;
    int nj = 0;
    foreach (var e in lista) {
      var k = (Pipa)G(e, "kite"); if (k.state != EstadoPipa.Voando) continue;
      if (!med.TryGetValue(k, out var m)) med[k] = m = new Med { nome = (string)G(e, "nome") };
      m.tot++; if ((bool)G(e, "parada")) m.par++;
      var vp = cam.WorldToViewportPoint(k.position);
      var c = (CerebroEmpinador)G(e, "cerebro");
      if (c != null && c.modo == CerebroEmpinador.Modo.Atacando && c.alvo == pj) nj++;
      if (vp.z <= 0 || vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1) continue;
      m.vis++; float x = Vector3.Dot(k.position, L);
      m.xmin = Mathf.Min(m.xmin, x); m.xmax = Mathf.Max(m.xmax, x); m.ymin = Mathf.Min(m.ymin, k.position.y); m.ymax = Mathf.Max(m.ymax, k.position.y);
      string md = c == null ? "sem cérebro" : c.modo == CerebroEmpinador.Modo.Empinando ? c.manobra.ToString() : c.modo.ToString();
      m.modos[md] = m.modos.TryGetValue(md, out var q) ? q + 1 : 1;
    }
    if (fase == 1) { amostras++; somaJ += nj; maxJ = Mathf.Max(maxJ, nj); if (pj != null && mis.EmContato(pj)) cruz++; }
    if (!foto && t > 20) { foto = true; ScreenCapture.CaptureScreenshot(EV + (fase == 0 ? "praca_cerebro.png" : "praca_pipa_jogador.png")); }
    if (t < 40) return;
    var vis = med.Values.Where(m => m.vis > m.tot / 2).ToList();
    var faixas = vis.Select(m => m.xmax - m.xmin).OrderBy(v => v).ToList(); var alt = vis.Select(m => m.ymax - m.ymin).OrderBy(v => v).ToList();
    Log($"{(fase == 0 ? "PRAÇA COM O CÉREBRO" : "PRAÇA COM A PIPA DO JOGADOR NO AR")} (40 s): pipas no ar medidas {med.Count}, dentro da câmera > metade do tempo {vis.Count}"
      + $" | passeio lateral (pipas à vista): mediana {(faixas.Count > 0 ? faixas[faixas.Count / 2] : 0):0.0} m, mín {(faixas.Count > 0 ? faixas[0] : 0):0.0}, máx {(faixas.Count > 0 ? faixas.Last() : 0):0.0}"
      + $" | sobe-e-desce: mediana {(alt.Count > 0 ? alt[alt.Count / 2] : 0):0.0} m"
      + (fase == 1 ? $" | atacando a pipa do jogador ao mesmo tempo: média {(amostras > 0 ? (float)somaJ / amostras : 0):0.0} máx {maxJ}, quadros cruzados {cruz}" : ""));
    foreach (var m in med.Values.OrderBy(m => m.nome)) Log($"   {m.nome}: à vista {100f * m.vis / Mathf.Max(1, m.tot):0}% congelada {100f * m.par / Mathf.Max(1, m.tot):0}% lateral {(m.vis > 0 ? m.xmax - m.xmin : 0):0.0} m alt {(m.vis > 0 ? m.ymax - m.ymin : 0):0.0} m | " + string.Join(" ", m.modos.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key}:{kv.Value}")));
    fase++; med.Clear(); foto = false; t0 = EditorApplication.timeSinceStartup;
    if (fase == 1) { Jogo.AlvoPilotoTeste = null; Jogo.PilotoTeste = true; if (!pj.Active) pj.Lancar(jog.PosicaoMao()); t0 += 15.0; amostras = somaJ = maxJ = cruz = 0; return; }
    Jogo.PilotoTeste = false; Log("FIM"); EditorApplication.update -= cb;
  }
}

// 08/12/2026 (vídeo do Eduardo): A) linha do jogador encostada na rabiola de uma criança, sem puxar, 4 s → rabiola NÃO corta;
// B) mesma coisa puxando 3/s → corta; C) linha do jogador de 20 m cruzando a linha de uma criança perto da mão dela, puxando 3/s → corta.
// sai em sonda_0812.txt
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); } return null; }
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/sonda_0812.txt";
  static Jogo j; static Pipa p, k; static Jogador jog; static EditorApplication.CallbackFunction cb; static int fase, cortes0; static float t0, tf, prox; static string nomeK;
  static readonly Vector3[] rb = new Vector3[64];
  static System.Collections.Generic.List<object> lista;
  static void Log(string s) { System.IO.File.AppendAllText(ARQ, $"{Time.time - t0:0.00} {s}\n"); }
  static bool PontoCauda(Pipa kk, out Vector3 M) {
    M = default;
    if (kk.tail) { int n = kk.PontosRabiola(rb); if (n < 6) return false; M = rb[n / 2]; return true; }
    var cf = kk.CaudaModelo; if (cf == null || !cf.isActiveAndEnabled || !cf.TemCauda) return false;
    var cads = (System.Collections.IList)Get(cf, "cadeias"); if (cads == null || cads.Count == 0) return false;
    var pts = (Vector3[])Get(cads[0], "p"); if (pts == null || pts.Length < 3) return false;
    M = pts[pts.Length / 2]; return true;
  }
  static float Fracao(Pipa kk) => kk.tail ? kk.FracaoRabiola : (kk.CaudaModelo != null ? kk.CaudaModelo.FracaoRestante : 1f);
  static object Escolher(System.Func<Pipa, bool> ok) { var mao = jog.PosicaoMao(); object best = null; float bd = 1e9f;
    foreach (var e in lista) { var kk = (Pipa)Get(e, "kite"); if (kk == null || kk.state != EstadoPipa.Voando || (bool)Get(e, "parada") || !ok(kk)) continue; float d = Vector3.Distance(kk.Ancora, mao); if (d < bd) { bd = d; best = e; } } return best; }
  static void IrPara(Pipa kk, float dist) { var lado = Vector3.Cross(Vector3.up, (kk.position - kk.Ancora).normalized).normalized; var a = kk.Ancora + lado * dist; a.y = jog.transform.position.y; jog.Teleportar(a); }
  static void Prender(Vector3 M, float Lmin) {
    var mao = jog.PosicaoMao(); var dir = M - mao; float dm = dir.magnitude; dir /= Mathf.Max(0.01f, dm);
    float L = Mathf.Max(Lmin, dm + 4f); var P = mao + dir * L; var pts = (Vector3[])Get(p, "linePts");
    for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(mao, P, i / (float)(pts.Length - 1));
    typeof(Pipa).GetField("anchor", F).SetValue(p, mao); p.position = P; p.velocity = Vector3.zero; p.lineLength = L; p.taut = 1f; p.slack = false;
  }
  static void Lancar() { if (p.state != EstadoPipa.Voando) { if (p.state == EstadoPipa.Perdida) p.Pegar(); else if (p.state != EstadoPipa.Guardada) p.Guardar(); p.Lancar(jog.PosicaoMao()); typeof(Jogo).GetField("empinando", F).SetValue(j, true); } }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    Jogo.PilotoTeste = false; Jogo.SoltarTeste = null; Jogo.PuxarTeste = null; Jogo.RecolherSegurandoTeste = null;
    lista = ((System.Collections.IEnumerable)Get(Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(), "praca_")).Cast<object>().ToList();
    var e = Escolher(kk => PontoCauda(kk, out _) && Fracao(kk) > 0.99f && kk.RabiolaCortes == 0);
    if (e == null) return "nenhuma criança no ar com cauda inteira";
    k = (Pipa)Get(e, "kite"); nomeK = (string)Get(e, "nome"); IrPara(k, 8f); Lancar();
    System.IO.File.WriteAllText(ARQ, $"A/B: criança {nomeK} cauda {Fracao(k):P0} modelo={!k.tail} cortesRabiola={k.RabiolaCortes} | linhaMinCorte={AjustesCorteLinha.Atual.linhaMinCorte}\n");
    cortes0 = k.RabiolaCortes; t0 = Time.time; fase = 0; tf = 0;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "sonda 0812 instalada: " + nomeK;
  }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    switch (fase) {
      case 0: case 1: {   // A (0) parado / B (1) puxando
        if (p.state != EstadoPipa.Voando) Lancar();
        if (PontoCauda(k, out var Mc)) Prender(Mc, 25f);
        if (fase == 1 && t >= prox) { Jogo.ToqueEspacoTeste = true; prox = t + 1f / 3f; }
        if (t >= tf + 4f) {
          Log($"{(fase == 0 ? "A parado" : "B puxando 3/s")}: cauda {Fracao(k):P0} cortesRabiola {cortes0}->{k.RabiolaCortes} puxoesJog={p.puxoesCombate} cacando(criança)={(k.cacando != null)}");
          cortes0 = k.RabiolaCortes; tf = t; prox = t;
          if (fase == 0) fase = 1; else {
            var e = Escolher(kk => kk != k && kk.lineLength > 25f); if (e == null) { Log("C: nenhuma criança"); Fim(); return; }
            k = (Pipa)Get(e, "kite"); nomeK = (string)Get(e, "nome"); IrPara(k, 5f); Lancar();
            Log($"C: criança {nomeK} nível {k.nivelLinha} linha {k.lineLength:0} | jogador nível {p.nivelLinha}"); fase = 2; }
        }
        break; }
      case 2: {
        if (p.state == EstadoPipa.Voando && k.state == EstadoPipa.Voando) Prender(k.PontoNaLinha(0.15f, out _), 20f);
        if (t >= prox && p.state == EstadoPipa.Voando) { Jogo.ToqueEspacoTeste = true; prox = t + 1f / 3f; }
        if (((int)(t * 2)) != ((int)((t - Time.deltaTime) * 2))) Log($"C contato={p.emCorteT > 0f} desgJog={p.lineWear:0.00} desgCri={k.lineWear:0.00} linhaJog={p.lineLength:0.0}");
        if (k.state != EstadoPipa.Voando) { Log($"C: CRIANÇA CORTADA em {t - tf:0.0}s com a linha do jogador em {p.lineLength:0.0} m (estado {k.state})"); Fim(); }
        else if (p.state != EstadoPipa.Voando) { Log($"C: JOGADOR CORTADO em {t - tf:0.0}s linha {p.lineLength:0.0} trecho={p.TrechoCortado:0.0} perda={p.PerdaCorte:0.0}"); Fim(); }
        else if (t - tf > 30f) { Log("C: SEM CORTE em 30 s"); Fim(); }
        break; }
    }
  }
  static void Fim() { Log("FIM"); EditorApplication.update -= cb; cb = null; }
}

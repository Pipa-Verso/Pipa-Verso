// 06/12 prova CQ item 4 (sem gravar): enrosco controlado com o código do jogo (Pipa.Embolar). Pipa A cortada posta a d m da linha
// de B (no ponto 60% da linha), chama Embolar(B, 0,6) e mede o deslocamento de A no mesmo quadro e nos 10 seguintes.
using UnityEngine; using System.Reflection; using System.Collections; using System.Collections.Generic; using System.Linq;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var p = t.GetProperty(n, F); if (p != null) return p.GetValue(o); } return null; }
  public static string Run() {
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>(); var ks = new List<PipaVerse.Pipa>();
    foreach (var e in (IList)G(mis, "praca_")) if ((int)G(e, "grupo") == 2) ks.Add((PipaVerse.Pipa)G(e, "kite"));
    var cam = Camera.main; var voando = ks.Where(k => k.state == PipaVerse.EstadoPipa.Voando).Where(k => { var vp = cam.WorldToViewportPoint(k.position); return vp.z > 0 && vp.x > 0.1f && vp.x < 0.9f && vp.y > 0.1f && vp.y < 0.9f; }).ToList();   // só as da tela (fora dela a Missão não calcula) if (voando.Count < 2) return "poucas na tela: " + voando.Count;
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(R(voando)); return $"{voando.Count} no ar";
  }
  static IEnumerator R(List<PipaVerse.Pipa> v) {
    var fPode = typeof(PipaVerse.Pipa).GetField("podeEnganchar", F); float[] ds = { 0.5f, 1f, 2f, 2.5f, 2.9f }; int nPar = Mathf.Min(ds.Length, v.Count / 2);
    for (int i = 0; i < nPar; i++) {
      var a = v[2 * i]; var b = v[2 * i + 1];
      var no = b.PontoNaLinha(0.6f, out var tg); var perp = Vector3.Cross(tg, Vector3.up).normalized;
      a.state = PipaVerse.EstadoPipa.Cortada; fPode.SetValue(a, true); a.position = no + perp * ds[i]; a.velocity = Vector3.zero;
      var fE = typeof(PipaVerse.Pipa).GetField("emboladaCorda", F);
      var antes = a.position; a.Embolar(b, 0.6f); var depois = a.position; bool emb = a.EmboladaEm == b;
      float maxStep = 0f; var prev = depois;
      float t0 = Time.time; var ctl = new PipaVerse.ControlesPipa(); for (int q = 0; q < 90; q++) { yield return null; a.Update(Time.deltaTime, a.Ancora, ctl);   // o passo físico (PassoEmbolada) que roda depois de um corte de verdade
        maxStep = Mathf.Max(maxStep, Vector3.Distance(a.position, prev)); prev = a.position; }
      Debug.Log($"[T06e2] d={ds[i]:F1} m do nó: embolou={emb} salto no quadro do enrosco {Vector3.Distance(antes, depois) * 100f:F0} cm; maior passo nos 90 quadros seguintes {maxStep * 100f:F1} cm (tempo de jogo {Time.time - t0:F2} s, timeScale {Time.timeScale}); corda {(float)fE.GetValue(a):F2} estado {a.state} embolada {a.EmboladaEm != null}; distância ao nó agora {Vector3.Distance(a.position, b.PontoNaLinha(0.6f, out _)):F2} m");
      yield return new WaitForSeconds(0.5f); }
    Debug.Log("[T06e2] fim");
  } }

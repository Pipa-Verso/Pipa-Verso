using UnityEngine; using System.Reflection; using System.Collections.Generic; using System.Linq; using System.Text;
// 17/10/2026: em Play, simula uma pipa de teste (fora da tela, mão 80 m acima da praça: sem telhados) com o vento do jogo e mede
// cada manobra de PipaManobras: elevação/azimute na janela do vento (graus), quanto andou, giro do bico, se caiu.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

  class Ex {
    List<PipaVerse.Demo.PassoManobra> r; int i; float t, feito, alvo, lado = 1f; public bool Ativa => r != null; public float W = 4f;
    public void Iniciar(List<PipaVerse.Demo.PassoManobra> rr) { r = rr; i = 0; t = 0; feito = 0; alvo = float.NaN; }
    public void Aplicar(float dt, PipaVerse.Pipa pipa, PipaVerse.ControlesPipa c) {
      if (r == null) return; if (pipa.state != PipaVerse.EstadoPipa.Voando) { r = null; return; }
      var p = r[i];
      c.steer = Mathf.Clamp(p.steer * lado, -1f, 1f); c.baixar = p.baixar && pipa.AlturaAcimaDaMao() > p.alturaMin; c.release = p.soltar; c.pull = p.recolher;
      t += dt; bool fim;
      if (p.giro > 0f) {
        if (float.IsNaN(alvo)) alvo = pipa.heading;
        float w = Mathf.Sign(p.steer) * lado * W; alvo += w * dt; feito += Mathf.Abs(w) * dt;
        pipa.heading = Mathf.Repeat(alvo + Mathf.PI, 2f * Mathf.PI) - Mathf.PI; c.steer = 0f;
        fim = feito >= p.giro;
      } else fim = t >= p.s || (p.baixar && !c.baixar && t > 0.05f);
      if (!fim) return; i++; t = 0; feito = 0; alvo = float.NaN; if (i >= r.Count) r = null;
    }
  }
  public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem jogo";
    var vento = (PipaVerse.Vento)typeof(PipaVerse.Jogo).GetField("vento", F).GetValue(jogo);
    var praca = (Vector3)typeof(PipaVerse.Jogo).GetField("praca", F).GetValue(jogo);
    var mao = praca + Vector3.up * 80f;
    var sb = new StringBuilder();
    const float dt = 1f / 60f;
    var w = vento.DirecaoBase(); w.y = 0; w.Normalize();
    var dir = Vector3.Cross(Vector3.up, w);
    (float el, float az) Ang(Vector3 p) { var d = (p - mao).normalized; return (Mathf.Asin(d.y) * Mathf.Rad2Deg, Mathf.Atan2(Vector3.Dot(d, dir), Vector3.Dot(d, w)) * Mathf.Rad2Deg); }
    var pipa = new PipaVerse.Pipa(vento, Color.white);
    var c = new PipaVerse.ControlesPipa();
    void Passo() { pipa.steerSpeed = 2.4f * Mathf.Lerp(1.6f, 3.2f, Mathf.Clamp01(pipa.lineLength / pipa.maxLine)); pipa.Update(dt, mao, c); }
    void Subir(float linha) {
      // como um jogador: dá linha em toques e deixa subir
      for (int k = 0; k < 40 && pipa.lineLength < linha; k++) {
        c.release = true; for (int i = 0; i < 30; i++) Passo(); c.release = false; for (int i = 0; i < 90; i++) Passo();
      }
      for (int i = 0; i < 240; i++) Passo();
    }
    pipa.Lancar(mao); Subir(40f);
    var a0 = Ang(pipa.position);
    sb.AppendLine($"subida: linha {pipa.lineLength:F1} m, elevação {a0.el:F0}°, azimute {a0.az:F0}°, altura {pipa.AlturaAcimaDaMao():F1} m, estado {pipa.state}");
    var ex = new Ex(); var so = new HashSet<string> { "cabecada", "cabecada_dupla", "oito", "rasante", "finta" };
    foreach (var W in new[] { 3f, 4.5f }) foreach (var m in PipaVerse.Demo.PipaManobras.Catalogo.Where(x => so.Contains(x.id))) { ex.W = W;
      if (pipa.state != PipaVerse.EstadoPipa.Voando || pipa.lineLength < 30f) { pipa.Guardar(); pipa.Lancar(mao); Subir(40f); }
      var ini = Ang(pipa.position); float elMin = ini.el, elMax = ini.el, azMin = ini.az, azMax = ini.az, cam = 0f, giro = 0f;
      var pa = pipa.position; float h0 = pipa.heading; float hAnt = h0; float L0 = pipa.lineLength;
      ex.Iniciar(PipaVerse.Demo.PipaManobras.Roteiros[m.id]); int n = 0;
      while (ex.Ativa && n < 60 * 15) {
        ex.Aplicar(dt, pipa, c); Passo(); n++;
        var a = Ang(pipa.position); elMin = Mathf.Min(elMin, a.el); elMax = Mathf.Max(elMax, a.el); azMin = Mathf.Min(azMin, a.az); azMax = Mathf.Max(azMax, a.az);
        cam += (pipa.position - pa).magnitude; pa = pipa.position;
        giro += Mathf.DeltaAngle(hAnt * Mathf.Rad2Deg, pipa.heading * Mathf.Rad2Deg); hAnt = pipa.heading;
      }
      c.baixar = c.release = c.pull = false; c.steer = 0;
      var fim = Ang(pipa.position);
      sb.AppendLine($"W{W} {m.nome,-15} {n / 60f:F1}s | elev {ini.el:F0}→[{elMin:F0}..{elMax:F0}]→{fim.el:F0}° az {ini.az:F0}→[{azMin:F0}..{azMax:F0}]→{fim.az:F0}° | percurso {cam:F1} m | bico girou {giro:F0}° | linha {L0:F0}→{pipa.lineLength:F0} m | {pipa.state}");
      for (int i = 0; i < 180; i++) Passo();   // descansa 3 s
    }
    pipa.Sumir();
    var raiz = (GameObject)typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(pipa); Object.Destroy(raiz);
    return sb.ToString().Replace("\"", "'");
  }
}

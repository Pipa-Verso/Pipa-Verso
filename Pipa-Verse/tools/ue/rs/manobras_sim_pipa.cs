using UnityEngine; using System.Reflection; using System.Collections.Generic; using System.Linq; using System.Text;
// 17/10/2026: em Play, simula uma pipa de teste (fora da tela, mão 80 m acima da praça: sem telhados) com o vento do jogo e mede
// cada manobra de PipaManobras: elevação/azimute na janela do vento (graus), quanto andou, giro do bico, se caiu.
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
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
    var ex = new PipaVerse.ManobraPipa();
    foreach (var m in PipaVerse.Demo.PipaManobras.Catalogo) {
      if (pipa.state != PipaVerse.EstadoPipa.Voando || pipa.lineLength < 30f) { pipa.Guardar(); pipa.Lancar(mao); Subir(40f); }
      var ini = Ang(pipa.position); float elMin = ini.el, elMax = ini.el, azMin = ini.az, azMax = ini.az, cam = 0f, giro = 0f;
      var pa = pipa.position; float h0 = pipa.heading; float hAnt = h0; float L0 = pipa.lineLength;
      ex.Iniciar(m.id, 1f); int n = 0;
      while (ex.Ativa && n < 60 * 15) {
        ex.Aplicar(dt, pipa, c); Passo(); n++;
        var a = Ang(pipa.position); elMin = Mathf.Min(elMin, a.el); elMax = Mathf.Max(elMax, a.el); azMin = Mathf.Min(azMin, a.az); azMax = Mathf.Max(azMax, a.az);
        cam += (pipa.position - pa).magnitude; pa = pipa.position;
        giro += Mathf.DeltaAngle(hAnt * Mathf.Rad2Deg, pipa.heading * Mathf.Rad2Deg); hAnt = pipa.heading;
      }
      c.baixar = c.release = c.pull = false; c.steer = 0;
      var fim = Ang(pipa.position);
      sb.AppendLine($"{m.nome,-15} {n / 60f:F1}s | elev {ini.el:F0}→[{elMin:F0}..{elMax:F0}]→{fim.el:F0}° az {ini.az:F0}→[{azMin:F0}..{azMax:F0}]→{fim.az:F0}° | percurso {cam:F1} m | bico girou {giro:F0}° | linha {L0:F0}→{pipa.lineLength:F0} m | {pipa.state}");
      for (int i = 0; i < 180; i++) Passo();   // descansa 3 s
    }
    pipa.Sumir();
    var raiz = (GameObject)typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(pipa); Object.Destroy(raiz);
    return sb.ToString().Replace("\"", "'");
  }
}

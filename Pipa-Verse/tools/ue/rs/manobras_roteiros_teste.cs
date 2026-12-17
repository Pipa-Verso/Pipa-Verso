using System.Collections.Generic; using PipaVerse.Demo;
// 17/10/2026: em Play, troca SÓ EM MEMÓRIA os roteiros a corrigir (Finta maior; Queda de Bico, Rasante e Arrastar saem do
// mergulho mais alto e com o bico voltando para cima), para medir e fotografar antes de gravar no ManobrasPipa.cs.
public static class Script {
  static PassoManobra T(float s, float steer = 0f, bool baixar = false, bool soltar = false, bool recolher = false, float alturaMin = 5f) =>
    new PassoManobra { s = s, steer = steer, baixar = baixar, soltar = soltar, recolher = recolher, alturaMin = alturaMin };
  static PassoManobra G(float giro, float steer) => new PassoManobra { giro = giro, steer = steer };
  const float PI = 3.14159265f;
  public static string Run() {
    var r = PipaManobras.Roteiros;
    r["finta"] = new List<PassoManobra> { T(0.3f, 1f), T(0.4f, 1f, baixar: true), T(0.6f, -1f), T(0.4f, -1f, baixar: true), T(0.3f, 1f), T(0.3f) };
    r["queda_de_bico"] = new List<PassoManobra> { T(0.8f, soltar: true), T(1.6f, baixar: true, alturaMin: 14f), G(PI, 0.8f), T(0.6f, recolher: true), T(0.6f) };
    r["rasante"] = new List<PassoManobra> { T(1f, baixar: true, alturaMin: 12f), G(PI * 0.5f, 0.8f), T(0.6f), T(0.3f, recolher: true) };
    r["arrastar"] = new List<PassoManobra> { T(0.6f, soltar: true), T(1.4f, 1f, baixar: true, alturaMin: 12f), G(PI * 0.5f, -0.8f), T(0.3f) };
    return "roteiros de teste aplicados em memória";
  }
}

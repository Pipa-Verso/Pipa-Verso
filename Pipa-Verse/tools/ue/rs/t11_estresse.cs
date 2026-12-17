// 18/11/2026 (T11): prova do teto da saída — 8 pancadas (acertoRosto, pico ~0 dBFS cada) juntas, 2D, volume 1, pelo grupo Efeitos
// do mixer: sem limitador a soma passaria de +10 dBFS. Mede o pico na saída (GetOutputData) e o que o LimitadorSaida viu.
using System.Collections; using System.IO; using UnityEngine;
public static class Script {
  const string STATUS = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t11_sons_cidade/gravar_status.txt";
  public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo"; j.StartCoroutine(T()); return "estresse"; }
  static IEnumerator T() {
    File.WriteAllText(STATUS, "estresse");
    var ouv = Object.FindAnyObjectByType<AudioListener>();
    bool tem = ouv != null && ouv.GetComponent<PipaVerse.Audio.LimitadorSaida>() != null;
    PipaVerse.Audio.LimitadorSaida.Zerar();
    var b = PipaVerse.Audio.BancoSons.Atual; var gs = new GameObject[8];
    for (int i = 0; i < 8; i++) { gs[i] = new GameObject("t11_estresse_" + i); var a = gs[i].AddComponent<AudioSource>(); a.spatialBlend = 0f; a.volume = 1f;
      a.clip = b.acertoRosto[i % b.acertoRosto.Length]; PipaVerse.Audio.MixSom.Por(a, PipaVerse.Audio.MixSom.Grupo.Efeitos); a.Play(); }
    float[] l = new float[8192], r = new float[8192]; float pico = 0f; float t0 = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - t0 < 1.5f) { AudioListener.GetOutputData(l, 0); AudioListener.GetOutputData(r, 1);
      for (int i = 0; i < l.Length; i++) pico = Mathf.Max(pico, Mathf.Abs(l[i]), Mathf.Abs(r[i])); yield return null; }
    foreach (var g in gs) Object.Destroy(g);
    float db(float x) => 20 * Mathf.Log10(Mathf.Max(x, 1e-9f));
    File.WriteAllText(STATUS, $"limitador no ouvinte={tem} grupo={(PipaVerse.Audio.MixSom.GrupoDe(PipaVerse.Audio.MixSom.Grupo.Efeitos)?.name ?? "null")} | entrada do limitador {db(PipaVerse.Audio.LimitadorSaida.PicoEntrada):F1} dBFS | saída do limitador {db(PipaVerse.Audio.LimitadorSaida.PicoSaida):F1} dBFS | redução máx {PipaVerse.Audio.LimitadorSaida.ReducaoMaxDb:F1} dB | pico medido na saída (GetOutputData) {db(pico):F1} dBFS\nFIM");
  }
}

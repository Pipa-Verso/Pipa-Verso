// 18/11/2026 (T11): prova do Normalize — em Play, toca SOZINHO (resto mudo) um clipe a volume 1, 2D, tom 1, e mede o pico na saída
// (AudioListener.GetOutputData). ARG = caminho em Resources (ex.: VozNpcs/01_ameacar_1). Resultado em gravar_status.txt.
using System.Collections; using System.IO; using UnityEngine;
public static class Script {
  const string ARG = "@ARG@"; const string STATUS = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t11_sons_cidade/gravar_status.txt";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem Jogo";
    AudioClip c;
    if (ARG.StartsWith("B:")) { var b = PipaVerse.Audio.BancoSons.Atual; var p = ARG.Substring(2).Split('.');
      object o = b; foreach (var n in p) o = o.GetType().GetField(n).GetValue(o); c = ((AudioClip[])o)[0]; }
    else c = Resources.Load<AudioClip>(ARG); if (c == null) return "clipe não achado " + ARG;
    j.StartCoroutine(T(c)); return "medindo " + ARG + " " + c.length + " s";
  }
  static IEnumerator T(AudioClip c) {
    File.WriteAllText(STATUS, "medindo");
    var todas = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
    foreach (var s in todas) s.mute = true;
    yield return new WaitForSecondsRealtime(0.6f);
    var go = new GameObject("t11_teste"); var a = go.AddComponent<AudioSource>(); a.spatialBlend = 0f; a.volume = 1f; a.clip = c; a.Play();
    float[] l = new float[8192], r = new float[8192]; float pico = 0f; float t0 = Time.realtimeSinceStartup;
    while (Time.realtimeSinceStartup - t0 < c.length + 0.3f) {
      foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (s != a) s.mute = true;
      AudioListener.GetOutputData(l, 0); AudioListener.GetOutputData(r, 1);
      for (int i = 0; i < l.Length; i++) { pico = Mathf.Max(pico, Mathf.Abs(l[i]), Mathf.Abs(r[i])); }
      yield return null;
    }
    Object.Destroy(go);
    foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) s.mute = false;
    File.WriteAllText(STATUS, $"{c.name}: pico na saída {20 * Mathf.Log10(Mathf.Max(pico, 1e-9f)):F1} dBFS\nFIM");
  }
}

// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. 8 s, a cada 0,1 s: velocidade no chão de cada Personagem a até 400 m e o clipe
// tocando NAQUELE instante. Desliza = intervalo com v > 0,3 m/s e clipe sem locomoção. Grava deslize_fino.txt.
using System.Collections; using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora do Play";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(Medir()); return "medindo 8 s → deslize_fino.txt"; }
  static bool Loc(string a) { if (string.IsNullOrEmpty(a)) return false; a = a.ToLowerInvariant();
    return a.Contains("andar") || a.Contains("corr") || a.Contains("caminh") || a.Contains("run") || a.Contains("walk") || a.Contains("trote") || a.Contains("pedal") || a.Contains("nadar"); }
  static Transform Corpo(PipaVerse.Personagem p) { var a = p.GetComponentInChildren<Animator>(); Transform h = null;
    if (a != null && a.isHuman) h = a.GetBoneTransform(HumanBodyBones.Hips);
    if (h == null) foreach (var t in p.GetComponentsInChildren<Transform>()) if (t.name.ToLowerInvariant().Contains("hips") || t.name.ToLowerInvariant().Contains("quadril")) { h = t; break; }
    return h != null ? h : p.transform; }
  static IEnumerator Medir() {
    var cam = Camera.main; var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.isActiveAndEnabled && (p.transform.position - cam.transform.position).magnitude < 400f).ToList();
    var corpo = ps.ToDictionary(p => p, p => Corpo(p)); var ant = ps.ToDictionary(p => p, p => corpo[p].position); var ruins = ps.ToDictionary(p => p, p => 0); var total = ps.ToDictionary(p => p, p => 0);
    var vmax = ps.ToDictionary(p => p, p => 0f); var ex = ps.ToDictionary(p => p, p => "");
    for (int q = 0; q < 80; q++) { float t0 = Time.time; yield return new WaitForSeconds(0.1f); float dt = Mathf.Max(1e-3f, Time.time - t0);
      foreach (var p in ps) { if (p == null) continue; var d = corpo[p].position - ant[p]; d.y = 0; ant[p] = corpo[p].position; float v = d.magnitude / dt;
        string c = p.ClipeReal ?? p.Animacao ?? "-"; total[p]++;
        if (v > 0.3f && !Loc(c)) { ruins[p]++; if (v > vmax[p]) { vmax[p] = v; ex[p] = c; } } } }
    var sb = new StringBuilder(); int n = 0;
    foreach (var p in ps) if (p != null && ruins[p] > 0) { n++; sb.AppendLine($"  {p.name}: {ruins[p]}/{total[p]} intervalos, v máx {vmax[p]:0.00} m/s com '{ex[p]}'"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/deslize_fino.txt",
      System.DateTime.Now.ToString("HH:mm:ss") + $" (QUADRIL) medidos {ps.Count} (quadril achado em {corpo.Count(kv => kv.Value != kv.Key.transform)}), com deslize {n}" + System.Environment.NewLine + sb); } }

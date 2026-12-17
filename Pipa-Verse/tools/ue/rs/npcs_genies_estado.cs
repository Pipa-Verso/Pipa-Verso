using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  int proprio = 0, espelho = 0, sem = 0, meshyVis = 0; var ex = new System.Collections.Generic.List<string>();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var p = m.GetComponent<PipaVerse.Personagem>();
    if (av == null || av.Raiz == null) { sem++; if (ex.Count < 10) ex.Add("sem Genies: " + m.name); continue; }
    if (p.Animator == av.AnimatorVisivel) proprio++; else espelho++;
    if (m.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled && !r.transform.IsChildOf(av.Raiz))) { meshyVis++; if (ex.Count < 10) ex.Add("meshy visível: " + m.name); } }
  return $"Genies direto {proprio}, ainda espelho {espelho}, sem Genies {sem}, Meshy visível {meshyVis} | " + string.Join("; ", ex) + $" | prontos {PipaVerse.Avatares.NpcsGenies.Prontos}/{PipaVerse.Avatares.NpcsGenies.Total}"; } }

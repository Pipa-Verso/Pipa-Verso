// Quantos moradores mostram o modelo Meshy (renderers do motor ligados) x Genies; lista os Meshy visíveis perto do jogador.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position; int gen = 0, mes = 0, nada = 0; var ex = new System.Collections.Generic.List<string>();
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
    if (p.GetComponent<PipaVerse.Jogador>()) continue;
    var av = p.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    bool genies = av && av.Raiz && av.Raiz.GetComponentsInChildren<Renderer>().Any(r => r.enabled);
    bool meshy = p.GetComponentsInChildren<Renderer>().Any(r => r.enabled && (!av || !av.Raiz || !r.transform.IsChildOf(av.Raiz)) && (r is SkinnedMeshRenderer));
    if (meshy) { mes++; if (ex.Count < 25) ex.Add($"{p.name}{(av ? "(tem Genies " + (av.Raiz ? "raiz" : "sem raiz") + ")" : "(sem Genies)")} {(p.transform.position - j).magnitude:F0}m"); }
    else if (genies) gen++; else nada++; }
  return $"Genies visível {gen}, Meshy visível {mes}, nenhum visível {nada} | " + string.Join("; ", ex); } }

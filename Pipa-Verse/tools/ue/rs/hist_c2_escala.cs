using UnityEngine;
public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var av = j.GetComponent<PipaVerse.Avatares.AvatarJogador>();
  string s = $"jogador escala {j.transform.localScale}; raiz {(av && av.Raiz ? av.Raiz.name + " " + av.Raiz.localScale : "nula")}";
  if (av && av.Raiz && av.Raiz.localScale == Vector3.zero) { av.Raiz.localScale = Vector3.one; s += " -> corrigida"; }
  foreach (var r in j.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false; return s; } }

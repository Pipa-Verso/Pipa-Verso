// o12c: teleporta o jogador para perto (5 m ao lado) do próximo estacionado do bairro @ARG@ que ainda procura vaga (ligado)
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var pov = GameObject.Find("PovoamentoCidade"); if (pov == null) return "sem povoamento";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  Transform alvo = null; int resta = 0;
  foreach (Transform c in pov.transform) { var ce = c.GetComponent<PipaVerse.CarroEstacionado>(); if (ce == null || !ce.precisaVaga || !c.name.StartsWith("carro_@ARG@_")) continue; resta++; if (alvo == null && c.gameObject.activeInHierarchy) alvo = c; }
  if (alvo == null) return $"nenhum ligado procurando vaga em @ARG@ (restam {resta}, desligados pelo ReguladorTransito)";
  var mi = typeof(PipaVerse.Jogo).GetMethod("ConferirPor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
  var p = alvo.position + alvo.right * 0f; var r = mi.Invoke(j, new object[] { new Vector3(p.x + 4f, float.NaN, p.z + 4f) });
  return $"ir {alvo.name} {alvo.position:F0} (restam {resta}) {r}"; } }

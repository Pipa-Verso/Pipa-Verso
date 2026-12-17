// 11/11/2026 item4: simula o que a REMONTAGEM faz com o morador sentado (PesNoChaoNpc.Usar -> primeiro = true; VoltarAoMotor +
// UsarVisual -> cadeira medida de novo). Arg em i4_remontar.txt: "zerar" = também zera a elevação guardada (1ª montagem).
using UnityEngine; using System.Linq; using System.IO;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var arg = File.Exists("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/i4_remontar.txt") ? File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/i4_remontar.txt").Trim() : "";
  var mo = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(m => m.name == "Morador sentado");
  var av = mo.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var pes = mo.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
  var c = mo.props.First(p => p != null && p.prop == "banquinho");
  pes.Usar(av.AnimatorVisivel); mo.VoltarAoMotor(); if (arg == "zerar") c.elevacao = 0f; mo.UsarVisual(av.Raiz);
  return $"remontado (simulado) {arg} | elevação guardada {c.elevacao * 100f:F1} cm"; } }

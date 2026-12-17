// 29/10/2026 (diagnóstico "meio-dia escuro e sem sombra"): PATCH DE TESTE, NÃO APLICADO. Roda pela fila (bash rs.sh) no Play,
// logo depois de pular o Prólogo por script (inicio_rs.cs). O Prólogo apaga o sol ao entrar no quarto (JogoPrologo.LuzDeDentro(true))
// e só o devolve ao sair do quarto pelo caminho normal (LuzDeDentro(false), JogoPrologo.cs:565). Pulando por script, o sol
// ficava desligado: dia escuro e sem sombra. Isto chama o mesmo LuzDeDentro(false) do jogo (sol e ambiente de volta).
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var m = typeof(PipaVerse.Jogo).GetMethod("LuzDeDentro", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  if (m == null) return "sem LuzDeDentro";
  m.Invoke(j, new object[] { false });
  var s = RenderSettings.sun; return "sol " + (s != null ? s.name + " ligado=" + s.isActiveAndEnabled + " força=" + s.intensity.ToString("F2") : "nenhum"); } }

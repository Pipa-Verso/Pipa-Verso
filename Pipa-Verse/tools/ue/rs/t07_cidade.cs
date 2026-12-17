// T7 13/12: no Play, modo e cena atuais + o que a HUD mostra de missão (para conferir "sem Missão atual" no online).
using System.Reflection; using UnityEngine; using UnityEngine.SceneManagement; using UnityEngine.UI;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t = typeof(PipaVerse.Jogo); var fl = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  string missao = ""; foreach (var tx in Object.FindObjectsByType<Text>(FindObjectsSortMode.None)) if (tx.isActiveAndEnabled && tx.text.Contains("Missão")) missao += "[" + tx.text.Replace("\n", " ") + "] ";
  return $"cena={SceneManager.GetActiveScene().name} online={PipaVerse.ModoJogo.Online} tela={(j != null ? t.GetField("tela", fl).GetValue(j) : "-")} EmCena={PipaVerse.Jogo.EmCena} textosMissao={missao}"; } }

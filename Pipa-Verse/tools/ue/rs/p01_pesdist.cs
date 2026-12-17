// 24/11 (P01 V2): ajusta no Play (sem recompilar) o Skate.pesDistMin do jogador — distância mínima entre as linhas tornozelo→ponta
// dos dois pés na remada. Uso: troque @VALOR@ (m) e rode com rs.sh. Sair do Play devolve o valor do código.
using UnityEditor; using UnityEngine; public static class Script { public static string Run() {
  if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j != null ? j.GetComponent<PipaVerse.Skate>() : null; if (sk == null) return "sem Skate";
  float antes = sk.pesDistMin; sk.pesDistMin = float.Parse("@VALOR@", System.Globalization.CultureInfo.InvariantCulture);
  return $"pesDistMin {antes:0.000} -> {sk.pesDistMin:0.000}";
} }

// O12L (15/11): ARG = "x z" -> setores prontos em volta (60 m)?
using UnityEngine; using System.Globalization;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(' '); var p = new Vector3(float.Parse(a[0], CultureInfo.InvariantCulture), 0, float.Parse(a[1], CultureInfo.InvariantCulture));
  int lp = 0; foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) if (lg.name.StartsWith("LP_") && !lg.name.Contains("_medio") && !lg.name.Contains("LOD1")) lp++;
  return $"pronto={PipaVerse.Mundo.StreamingSetores.ProntoEm(p, 60f)} LP carregados {lp} jogador {PipaVerse.Jogador.Atual?.transform.position}"; } }

// t15: liga/desliga o RecolherNoite (teste antes/depois) e põe a hora. ARG "true|false;hora"
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play";
  var a = "@ARG@".Split(';'); PipaVerse.RecolherNoite.Ativo = a[0] == "true";
  if (a.Length > 1 && a[1] != "") PipaVerse.CicloDiaNoite.DefinirHora(float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture));
  return $"ativo={PipaVerse.RecolherNoite.Ativo} hora={PipaVerse.CicloDiaNoite.Hora:F2} fracao={PipaVerse.RecolherNoite.Fracao:F2} empFora={PipaVerse.RecolherNoite.EmpinadoresFora} paradosFora={PipaVerse.RecolherNoite.ParadosFora} caes={PipaVerse.RecolherNoite.CaesNosLugares}"; } }

// item 11 (29/10): estado do dia/noite e do menu
using UnityEngine;
public static class Script { public static string Run() {
  var s = RenderSettings.sun; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  string tela = "?"; if (j != null) { var f = typeof(PipaVerse.Jogo).GetField("tela", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); if (f != null) tela = f.GetValue(j).ToString(); }
  return $"modo={PipaVerse.CicloDiaNoite.Modo} hora={PipaVerse.CicloDiaNoite.Hora:0.00} noite={PipaVerse.CicloDiaNoite.Noite:0.00} sol={(s!=null?s.intensity:0):0.00} amb={RenderSettings.ambientSkyColor.grayscale:0.000} timeScale={Time.timeScale} tela={tela} pref={(PlayerPrefs.HasKey("pipaverse.diaNoite")?PlayerPrefs.GetInt("pipaverse.diaNoite").ToString():"(nenhum)")}";
} }

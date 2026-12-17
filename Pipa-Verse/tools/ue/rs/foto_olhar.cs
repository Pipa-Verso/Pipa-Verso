using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  typeof(PipaVerse.Jogo).GetMethod("OlharFoto", F).Invoke(j, null); var t = GameObject.Find("foto_na_mao"); return "olhar " + (t ? t.transform.localPosition.ToString("F3") : "sem foto na mão"); } }

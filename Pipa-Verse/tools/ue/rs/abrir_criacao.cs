using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "não está em Play";
  var jd = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "Jogo");
  jd.GetType().GetMethod("AbrirCriacao", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(jd, null); return "criação aberta"; } }

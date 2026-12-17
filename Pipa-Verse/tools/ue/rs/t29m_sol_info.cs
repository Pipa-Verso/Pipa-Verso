using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var s = RenderSettings.sun; return $"sol ligado={(s != null && s.isActiveAndEnabled)} hora={PipaVerse.CicloDiaNoite.Hora:F1} mapCaptures={typeof(PipaVerse.Jogo).GetField("mapCaptures", F).GetValue(j)} jogador={Camera.main.transform.position:F0}"; } }

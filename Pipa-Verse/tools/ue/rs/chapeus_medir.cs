using UnityEngine;
public static class Script { public static string Run() {
  var a = Object.FindFirstObjectByType<PipaVerse.Avatares.AvatarJogador>();
  var m = a != null ? a.GetComponentInChildren<PipaVerse.AvatarProprio.AvatarMontado>() : Object.FindFirstObjectByType<PipaVerse.AvatarProprio.AvatarMontado>();
  if (m == null) return "sem AvatarMontado";
  return m.MedirTodosChapeus(false, 0.001f);
} }

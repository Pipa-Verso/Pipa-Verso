// Em Play, com a criação aberta: vai para a sub-aba pedida (arquivo Temp/criacao_sub.txt, padrão "medidas").
using System.Reflection; using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var c = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(m => m.GetType().Name == "CriacaoGenies");
  if (c == null) return "sem criação";
  var sub = System.IO.File.Exists("Temp/criacao_sub.txt") ? System.IO.File.ReadAllText("Temp/criacao_sub.txt").Trim() : "medidas";
  c.GetType().GetMethod("MudarSub", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(c, new object[] { sub });
  return "sub=" + sub + " ativa=" + c.isActiveAndEnabled; } }

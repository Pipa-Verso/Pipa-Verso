using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
  var t = System.Type.GetType("PipaVerse.FutebolPES.PeladaPES, Assembly-CSharp"); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  return $"PeladaPES compilada: RotaEntrada={t.GetMethod("RotaEntrada", bf) != null} RotaSaida={t.GetMethod("RotaSaida", bf) != null} AndarSaidas={t.GetMethod("AndarSaidas", bf) != null} MedirPassagens={t.GetMethod("MedirPassagens", bf) != null} compilando={EditorApplication.isCompiling}";
} }

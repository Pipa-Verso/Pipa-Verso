using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
  var mt = typeof(PipaVerse.Demo.MenuInicial).GetMethods().First(x => x.Name == "Mostrar");
  var ps = mt.GetParameters().Select((p, i) => i == 0 ? (object)false : (p.HasDefaultValue ? p.DefaultValue : (p.ParameterType.IsValueType ? System.Activator.CreateInstance(p.ParameterType) : null))).ToArray();
  mt.Invoke(m, ps); return "menu fechado (" + ps.Length + " parâmetros)"; } }

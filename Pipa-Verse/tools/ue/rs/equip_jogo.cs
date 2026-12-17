// 16/10/2026: fecha o menu e põe a tela em Jogo (teste visual)
using System.Linq; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var m = Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>();
  var mt = typeof(PipaVerse.Demo.MenuInicial).GetMethods().First(x => x.Name == "Mostrar");
  mt.Invoke(m, mt.GetParameters().Select((p, i) => i == 0 ? (object)false : (p.HasDefaultValue ? p.DefaultValue : (p.ParameterType.IsValueType ? System.Activator.CreateInstance(p.ParameterType) : null))).ToArray());
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var f = typeof(PipaVerse.Jogo).GetField("tela", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
  f.SetValue(j, System.Enum.Parse(f.FieldType, "Jogo")); return "tela=" + f.GetValue(j); } }

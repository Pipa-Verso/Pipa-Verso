using UnityEngine; using System.Linq;
public static class Script { public static string Run() { return string.Join(" | ", PipaVerse.Demo.Interativo.Todos.Where(i => i != null && ((i.rotulo??"").Contains("entrar")||i.name.ToLower().Contains("barb"))).Select(i => i.name+"="+i.rotulo).Distinct().Take(40)); } }

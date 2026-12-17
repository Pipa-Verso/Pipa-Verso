using System.Linq; using UnityEngine; using PipaVerse.Demo;
public static class Script { public static string Run() {
  var i = Interativo.Todos.FirstOrDefault(x => x && x.name == "interativo_diaria_roupa"); if (!i) return "sem interativo_diaria_roupa";
  i.aoInteragir(); return "usou interativo_diaria_roupa; ativo agora=" + i.ativo; } }

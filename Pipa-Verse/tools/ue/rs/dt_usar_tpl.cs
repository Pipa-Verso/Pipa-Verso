using System.Linq; using UnityEngine; using PipaVerse.Demo;
public static class Script { public static string Run() {
  var i = Interativo.Todos.FirstOrDefault(x => x && x.name == "NOME"); if (!i) return "sem NOME";
  i.aoInteragir(); return "usou NOME; ativo agora=" + i.ativo; } }

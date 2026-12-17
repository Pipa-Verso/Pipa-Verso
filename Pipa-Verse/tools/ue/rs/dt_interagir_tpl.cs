using System.Linq; using UnityEngine; using PipaVerse.Demo;
public static class Script { public static string Run() {
  var i = Interativo.Todos.FirstOrDefault(x => x && x.name == "NOME"); if (!i) return "sem NOME";
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); jog.Teleportar(i.transform.position + new Vector3(1.5f, -1f, 0) ); 
  i.aoInteragir(); return "interagiu NOME ativo=" + i.ativo; } }

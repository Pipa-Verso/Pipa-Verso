using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var p = Object.FindFirstObjectByType<PipaVerse.Jogador>().Posicao;
  return string.Join(" | ", PipaVerse.Demo.Interativo.Todos.Where(i => Vector3.Distance(i.transform.position, p) < 8f).Select(i => $"{i.name} '{i.rotulo}' ativo={i.ativo} {i.transform.position:F2} alc={i.alcance}")); } }

// 06/12 teste item 6 (só lê): mochila do jogador × camada de fora da roupa, na pose atual (mesma conta do MochilaSobreRoupa)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var bag = PipaVerse.Jogador.Atual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("roupa_genies_mochila"));
  return bag == null ? "sem mochila" : PipaVerse.Demo.MochilaSobreRoupa.Medir(bag.gameObject, bag.parent); } }

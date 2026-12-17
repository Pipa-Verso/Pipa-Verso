using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var it = PipaVerse.Demo.Interativo.Todos.FirstOrDefault(i => i != null && i.name.Contains("prologo_Foto_Equipe")); if (it == null) return "nao achei";
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  var dir = jog.Posicao - it.transform.position; dir.y = 0; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.back;
  var alvo = it.transform.position + dir * 1.0f; alvo.y = jog.Posicao.y + 0.02f; jog.Teleportar(alvo);
  return "interativo em " + it.transform.position + " jogador em " + jog.Posicao; } }

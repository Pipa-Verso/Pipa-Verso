// 25/11/2026 (P01): só para TESTE em Play (sem gravar). O save está no Cap. 1 com a perseguição do "Mandado" (JogoCapitulo1.cs:288–372):
// o Cachorro_Mandado foge em volta do jogador e a corrotina CachorroFogeComMandado termina quando o jogador ENCOSTA no cão. Com o jogador
// teleportado para a pista, o cão vem correndo para perto (fuga relativa ao jogador) e pode esbarrar nele em cima do skate.
// Aqui: o cão vai para longe (600 m) e fica parado (Cachorro e NavMeshAgent desligados), então a corrotina fica esperando sem mexer em
// nada. Sair do Play devolve tudo. Devolve onde o cão estava e a distância até o jogador.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (!EditorApplication.isPlaying) return "fora do Play";
  var cao = GameObject.Find("Cachorro_Mandado"); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  if (cao == null) return "sem Cachorro_Mandado (missão do cão não está ativa)";
  var antes = cao.transform.position; float dist = j != null ? Vector3.Distance(antes, j.transform.position) : -1f;
  var ag = cao.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (ag != null) ag.enabled = false;
  foreach (var mb in cao.GetComponents<MonoBehaviour>()) if (mb != null && mb.GetType().Name == "Cachorro") mb.enabled = false;
  cao.transform.position = (j != null ? j.transform.position : antes) + new Vector3(600f, 0f, 600f);
  return $"cão do mandado tirado do caminho: estava em ({antes.x:0.0},{antes.y:0.0},{antes.z:0.0}), a {dist:0.0} m do jogador; agora a ~850 m, parado";
} }

using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var c = j.transform.position;
  var alvo = GameObject.Find("Pedras_fundo").GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Pedra_fundo") && t.lossyScale.x > 0.6f)
     .Where(t => { var n = PipaVerse.AguaMundo.Nivel(t.position); return n != null && n.Value - t.position.y > 2f; }).OrderBy(t => (t.position - c).sqrMagnitude).First();
  float ag = PipaVerse.AguaMundo.Nivel(alvo.position).Value;
  j.Teleportar(new Vector3(alvo.position.x + 4f, ag - 1f, alvo.position.z)); PipaVerse.Jogo.DirTeste = null; j.facing = Mathf.Atan2(-1f, 0f);
  return "pedra " + alvo.name + " em " + alvo.position.ToString("F1") + " esc " + alvo.lossyScale.x.ToString("F2");
} }

using System.Reflection; using UnityEngine; using PipaVerse; using PipaVerse.Diarias;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var g = (GatoMissao)typeof(Jogo).GetField("gatoCida", F).GetValue(j); if (!g) return "sem gato";
  var an = g.GetComponentInChildren<Animator>(); var st = an.GetCurrentAnimatorStateInfo(0);
  string nome = st.IsName("Correr") ? "Correr" : st.IsName("Andar") ? "Andar" : st.IsName("Parado") ? "Parado" : "?";
  var jog = Object.FindFirstObjectByType<Jogador>();
  string chao = Physics.Raycast(g.transform.position + Vector3.up * 0.5f, Vector3.down, out var h, 2f, ~0, QueryTriggerInteraction.Ignore) ? $"{h.point.y:F2} {h.collider.name}" : "nada";
  return $"modo {g.modo} anim {nome} speed {an.speed:F2} pos {g.transform.position:F2} chão {chao} dist jogador {Vector3.Distance(g.transform.position, jog.transform.position):F1}"; } }

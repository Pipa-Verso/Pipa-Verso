using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == "Empinador_Nina"); if (!p) return "sem Nina";
  var mv = p.GetComponent<PipaVerse.Demo.PersonagemMovel>();
  p.LimitesCorrer(mv.animAndar, mv.animCorrer, 3.2f, out float sai, out float entra);
  return $"andar={mv.animAndar} nat={p.VelocidadeNatural(mv.animAndar)} correr={mv.animCorrer} nat={p.VelocidadeNatural(mv.animCorrer)} sai={sai:F2} entra={entra:F2} RITMO_CORRER_MIN={PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MIN} MAX={PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX} clipe={p.ClipeReal}";
} }

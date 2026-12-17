using UnityEngine; using System.Linq; using System.Reflection;
public static class Script { public static string Run() { var jog = PipaVerse.Jogador.Atual.transform.position; const BindingFlags BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var m = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetMethod("RazaoPernas", BF);
  return string.Join(" | ", Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Empinador_")).OrderBy(p => (p.transform.position - jog).sqrMagnitude).Take(6)
    .Select(p => { var pes = p.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); float r = pes != null ? (float)m.Invoke(pes, null) : -1f;
      return $"{p.name} razão {r:F3} escala {p.Animator.transform.lossyScale.y:F3} humanScale {p.Animator.humanScale:F3} fatorCorrer {p.fatorCorrer:F3} vnatAndar {p.VelocidadeNatural("andar"):F3} clipe {p.ClipeReal} speed {p.Animator.speed:F2}"; })); } }

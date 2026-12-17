using UnityEngine;
public static class Script { public static string Run() {
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var t = jog.transform;
  var rb = jog.GetComponent<Rigidbody>(); var cc = jog.GetComponent<CharacterController>();
  return $"pos {t.position:F1} pai {(t.parent ? t.parent.name : "-")} raiz {t.root.name} rb {(rb ? rb.linearVelocity.ToString("F1") + " kin " + rb.isKinematic : "-")} cc {(cc ? cc.velocity.ToString("F1") : "-")} ativo {jog.enabled}"; } }

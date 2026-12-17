using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "play=" + Application.isPlaying + "\n";
  var cc = Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None).Where(c => c.gameObject.layer == PipaVerse.Tri.CamadaJogador).ToArray();
  foreach (var c in cc) { var j = c.transform.root; s += "jogador " + j.name + " pos=" + c.transform.position + "\n";
    foreach (var k in Physics.OverlapSphere(c.transform.position + Vector3.up, 3f, (1 << PipaVerse.Tri.CamadaMoradores) | (1 << PipaVerse.Tri.CamadaJogador), QueryTriggerInteraction.Collide))
      s += "  " + k.name + " " + k.GetType().Name + " cam=" + LayerMask.LayerToName(k.gameObject.layer) + " trig=" + k.isTrigger + " ext=" + k.bounds.extents.ToString("0.00") + " rb=" + (k.attachedRigidbody ? k.attachedRigidbody.name : "-") + " raiz=" + k.transform.root.name + "\n"; }
  return s; } }

// 03/12/2026 (ep. 6): câmera DO JOGO (CameraRig yaw/pitch) atrás do jogador olhando a pipa dele; nada de câmera nova
using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play"; var F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador",F).GetValue(j);
  var p = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>().pipaJogador; var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig",F).GetValue(j);
  var pe = jog.Posicao; var alvo = p.position; float dx = alvo.x-pe.x, dz = alvo.z-pe.z;
  rig.yaw = Mathf.Atan2(dx, -dz); rig.pitch = Mathf.Clamp(Mathf.Atan2(alvo.y-(pe.y+1.6f), Mathf.Sqrt(dx*dx+dz*dz))*0.7f, 0f, 0.6f);
  return $"olhando pipa {p.state} a {Vector3.Distance(pe,alvo):0} m alt {alvo.y-pe.y:0} canBeCut={p.canBeCut}";
} }

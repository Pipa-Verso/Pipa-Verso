// 12/12/2026: teste do Otávio novo (só Play, SemGravar): câmera do jogo com pitch/distância/yaw dados (ARG "pitch;dist;dyaw_graus")
// e Otávio a 'dist' m na frente da câmera, girado para mostrar frente/lado conforme dyaw.
using System.Reflection; using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { const string ARG="@ARG@"; public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  if (!PipaVerse.Demo.EstadoDemo.SemGravar) return "SemGravar desligado";
  var a = ARG.Split(';').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var rig = typeof(PipaVerse.Jogo).GetFields(bf).Select(x => x.GetValue(jogo)).OfType<PipaVerse.CameraRig>().FirstOrDefault();
  rig.pitch = a[0]; rig.distancia = a[1];
  var en = typeof(PipaVerse.Jogo).GetField("entrada", bf)?.GetValue(jogo) as PipaVerse.Entrada; if (en != null) en.pointerLocked = true;
  var ot = typeof(PipaVerse.Jogo).GetField("otavio", bf)?.GetValue(jogo) as Component;
  var jog = typeof(PipaVerse.Jogo).GetField("jogador", bf)?.GetValue(jogo) as PipaVerse.Jogador;
  var f = rig.Frente();
  var p = jog.Posicao + f * 2.5f + rig.Direita() * 1.6f;
  ot.transform.position = p; ot.transform.rotation = Quaternion.LookRotation(-f, Vector3.up) * Quaternion.Euler(0, a[2], 0);
  return $"cam={Camera.main.transform.position} otavio={p} rotY={ot.transform.eulerAngles.y:F0}";
} }

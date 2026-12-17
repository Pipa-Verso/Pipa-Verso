// 11/12/2026: teste do Otávio novo: inclina a câmera do jogo (CameraRig.pitch = @ARG@) para enquadrar o Otávio inteiro. Só no Play.
using System.Reflection; using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var f = typeof(PipaVerse.Jogo).GetFields(bf).FirstOrDefault(x => x.FieldType == typeof(PipaVerse.CameraRig));
  var rig = f?.GetValue(jogo) as PipaVerse.CameraRig; if (rig == null) return "sem CameraRig";
  rig.pitch = @ARG@f;
  var en = typeof(PipaVerse.Jogo).GetField("entrada", bf)?.GetValue(jogo) as PipaVerse.Entrada; if (en != null) en.pointerLocked = true;   // tira o cartão "Clique para jogar" da foto
  var c = Camera.main.transform;
  return $"pitch={rig.pitch} cam={c.position} fwd={c.forward}";
} }

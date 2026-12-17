// #7: quantos carros, quantos com motorista visível, avatares no grupo, tempo de quadro.
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var ms = Object.FindObjectsByType<PipaVerse.Motorista>(FindObjectsSortMode.None); var mv = Object.FindObjectsByType<PipaVerse.MotoristaVeiculo>(FindObjectsSortMode.None);
  var cam = Camera.main.transform.position; var perto = mv.Where(x => (x.transform.position - cam).magnitude < 110).ToList();
  return $"veículos {ms.Length}; com animação de motorista {mv.Length}; perto (<110 m) {perto.Count}, desses com avatar {perto.Count(x => x.TemAvatar)}; total com avatar {mv.Count(x => x.TemAvatar)}; andando {ms.Count(x => x.v > 0.5f)}; quadro {Time.smoothDeltaTime * 1000:F1} ms"; } }

// 12/11/2026 o12d (Play): SÓ LÊ — lâmpadas de poste que alcançam uma sala de dentro (as que fazem sombra à noite), salas,
// posição do jogador e o estado de sombra/qualidade. Para escolher o lugar das fotos.
using UnityEngine; using System.Reflection; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  const BindingFlags T = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = PipaVerse.CicloDiaNoite.Instancia; if (c == null) return "sem ciclo";
  var lamp = (List<Vector3>)typeof(PipaVerse.CicloDiaNoite).GetField("lampadas", T).GetValue(c);
  var perto = (List<bool>)typeof(PipaVerse.CicloDiaNoite).GetField("lampadaPertoDeSala", T).GetValue(c);
  var salas = (List<Bounds>)typeof(PipaVerse.CicloDiaNoite).GetField("salasMarcadas", T).GetValue(c);
  var jog = PipaVerse.Jogador.Atual; var p = jog != null ? jog.transform.position : Vector3.zero;
  var s = new System.Text.StringBuilder();
  s.Append($"jogador {p} | lampadas {lamp.Count} pertoDeSala {perto.Count(b => b)} salas {(salas == null ? -1 : salas.Count)}\n");
  var idx = Enumerable.Range(0, lamp.Count).Where(i => i < perto.Count && perto[i]).OrderBy(i => (lamp[i] - p).sqrMagnitude).Take(8);
  foreach (var i in idx) s.Append($"  lampada {i} {lamp[i]} dist {(lamp[i] - p).magnitude:F0}\n");
  if (salas != null) foreach (var b in salas.OrderBy(b => (b.center - p).sqrMagnitude).Take(6)) s.Append($"  sala {b.center} {b.size}\n");
  return s.ToString();
} }

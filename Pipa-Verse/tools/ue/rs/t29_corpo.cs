using UnityEngine; using System.Reflection; using System.Linq;
public static class Script { public static string Run() { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).First(x => x.name == "Morador da cidade 31");
  var c = m.GetComponentInChildren<PipaVerse.GTA4.CorpoAtivo>(); if (c == null) c = m.GetComponentInParent<PipaVerse.GTA4.CorpoAtivo>();
  if (c == null) return "sem corpo";
  var partes = (System.Array)typeof(PipaVerse.GTA4.CorpoAtivo).GetField("partes", F).GetValue(c);
  int nulos = 0; if (partes != null) foreach (var o in partes) { if (o == null) { nulos++; continue; } if (o.GetType().GetField("rb", F).GetValue(o) == null) nulos++; }
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  return $"montado={c.Montado} partes={(partes == null ? -1 : partes.Length)} nulos={nulos} estado={c.Estado} dist jogador={Vector3.Distance(jog.transform.position, m.transform.position):F1} pos={m.transform.position}"; } }

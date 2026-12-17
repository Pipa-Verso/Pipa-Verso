// 11/11/2026 (item 8): pedestres com o chão acima de 2,2 m (onde estão e em cima de quê)
using System.Collections.Generic; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var l = new List<string>();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) { if (m.info == null || m.info.kind != "pedestre") continue;
    var p = m.transform.position; if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 6.5f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || h.point.y < 2.2f) continue;
    var ag = m.GetComponent<PipaVerse.AgendaNpc>(); l.Add($"{m.name}@{p:F1} sobre '{h.collider.name}' pai '{(h.collider.transform.parent != null ? h.collider.transform.parent.name : "-")}' [{(ag != null ? ag.Descricao : "-")}] recolhido={m.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null}"); }
  return l.Count + "\n" + string.Join("\n", l); } }

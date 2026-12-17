// 10/11/2026: onde estão os moradores (por bairro) e quantos estão debaixo de prédio
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var bs = new (string n, Vector3 c, Vector2 m)[] { ("Vila", new Vector3(0,0,-50), new Vector2(150,180)), ("LajeNova", new Vector3(-10,0,323), new Vector2(165,125)), ("Arena", new Vector3(371,0,49), new Vector2(168,150)), ("Centro", new Vector3(371,0,371.5f), new Vector2(160,157)), ("Parque", new Vector3(778,0,354), new Vector2(190,142)), ("Praca", new Vector3(771,0,40), new Vector2(184,124)) };
  var cont = new int[bs.Length]; var sob = new int[bs.Length]; int total = 0;
  foreach (var mi in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var p = mi.transform.position; total++;
    for (int i = 0; i < bs.Length; i++) if (Mathf.Abs(p.x - bs[i].c.x) <= bs[i].m.x && Mathf.Abs(p.z - bs[i].c.z) <= bs[i].m.y) {
      cont[i]++;
      if (Physics.Raycast(new Vector3(p.x, 250f, p.z), Vector3.down, out var h, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && h.point.y > p.y + 1.5f) sob[i]++;
      break; } }
  string s = "moradores " + total + " | "; for (int i = 0; i < bs.Length; i++) s += $"{bs[i].n} {cont[i]} (debaixo de algo {sob[i]}); "; return s; } }

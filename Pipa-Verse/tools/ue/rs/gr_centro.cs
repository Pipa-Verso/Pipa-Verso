// 10/11/2026 noite: censo do Centro (moradores no bairro, no miolo, recolhidos, em casa, montados e visíveis) + leva o jogador
using UnityEngine;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  Vector3 c = new Vector3(371f, 0f, 371.5f); int tot = 0, mio = 0, rec = 0, casa = 0, mont = 0, vis = 0, vis60 = 0;
  var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.Posicao : Vector3.zero;
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var p = m.transform.position; if (Mathf.Abs(p.x - c.x) > 160f || Mathf.Abs(p.z - c.z) > 157f) continue; tot++;
    if (new Vector2(p.x - c.x, p.z - c.z).sqrMagnitude < 95f * 95f) mio++;
    if (m.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null) rec++;
    var ag = m.GetComponent<PipaVerse.AgendaNpc>(); if (ag != null && ag.Escondido) casa++;
    var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    if (av != null && av.Raiz != null) { mont++; bool v = false; foreach (var r in av.Raiz.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled && r.gameObject.activeInHierarchy) { v = true; break; }
      if (v) { vis++; if ((p - pj).sqrMagnitude < 60f * 60f) vis60++; } } }
  return $"Centro: moradores {tot} (miolo 95 m {mio}) | recolhidos {rec} | em casa {casa} | montados {mont} | visíveis {vis} (a 60 m do jogador {vis60}) | jogador {pj:F0} | hora {PipaVerse.CicloDiaNoite.Hora:F1}"; } }

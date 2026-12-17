// 31/10/2026 (raios em cache): em Play, confere que os pés dos moradores continuam no chão e que o chão guardado dos cães bate
// com um raio novo. Pés: |resíduo| e, para cada pé, a sola contra um raio NOVO (sem cache). Cães: chão guardado × raio novo.
using UnityEngine; using System.Linq; using System.Reflection; using System.Collections.Generic;
public static class Script { public static string Run() {
  var bf = BindingFlags.NonPublic | BindingFlags.Instance; var tP = typeof(PipaVerse.Avatares.PesNoChaoNpc);
  var res = new List<float>(); var difPe = new List<float>(); int ativos = 0;
  foreach (var p in Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None)) {
    var anim = tP.GetField("anim", bf).GetValue(p) as Animator; if (anim == null || !anim.gameObject.activeInHierarchy || float.IsNaN(p.Residuo)) continue;
    ativos++; res.Add(Mathf.Abs(p.Residuo));
    var raioDe = (Vector3[])tP.GetField("raioDe", bf).GetValue(p); var chaoY = (float[])tP.GetField("chaoY", bf).GetValue(p);
    for (int i = 0; i < 4; i++) { if (float.IsNaN(chaoY[i]) || raioDe[i] == Vector3.zero) continue;
      if (Physics.Raycast(raioDe[i] + Vector3.up * 1.2f, Vector3.down, out var h, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) difPe.Add(Mathf.Abs(h.point.y - chaoY[i])); } }
  var tC = System.Type.GetType("PipaVerse.CaoDeRua, Assembly-CSharp"); var difCao = new List<float>(); int caes = 0;
  if (tC != null) foreach (var c in Object.FindObjectsByType(tC, FindObjectsSortMode.None)) {
    var m = (MonoBehaviour)c; if (!(bool)tC.GetField("temChao", bf).GetValue(c)) continue; caes++;
    var pos = m.transform.position; float y = (float)tC.GetField("chaoY", bf).GetValue(c);
    if (Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out var h, 1.4f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) difCao.Add(Mathf.Abs(h.point.y - y)); }
  string S(List<float> l) => l.Count == 0 ? "n=0" : $"n={l.Count} média {l.Average() * 1000:F1} mm, máx {l.Max() * 1000:F1} mm";
  return $"moradores com pés ativos {ativos} | resíduo do ajuste: {S(res)} | chão guardado × raio novo (pés): {S(difPe)} | cães {caes}: chão guardado × raio novo {S(difCao)}";
} }

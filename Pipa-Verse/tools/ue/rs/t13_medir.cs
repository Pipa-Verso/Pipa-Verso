// T13 20/10 — SÓ LEITURA: mede as casas de CasasNovas/LajeNova_Favela (chão, sobreposição, frente para a rua, corredor) e grava as
// pegadas finais (4 cantos x,z + base y) em tools/agentes_20-10/T13/casas_favela_pegadas.json (para o R1 / ruas).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script { public static string Run() {
  var cn = GameObject.Find("ReeloCityBairros")?.transform.Find("CasasNovas"); var raiz = cn?.Find("LajeNova_Favela"); if (!raiz) return "sem LajeNova_Favela";
  int velhas = 0; foreach (var g in new[] { "LajeNova", "LajeNova_mais" }) { var t = cn.Find(g); if (t) foreach (Transform c in t) if (!c.name.Contains("Predio1")) velhas++; }
  var J = JObject.Parse(System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/malha/unity/malha_viaria.json"));
  var eixos = ((JArray)J["_eixos"]).Select(e => ((JArray)e["pts"]).Select(q => new Vector2((float)q[0], (float)q[1])).ToList()).ToList();
  Vector2 Rua(Vector2 q) { Vector2 best = q; float bd = 1e9f; foreach (var a in eixos) for (int i = 1; i < a.Count; i++) { var ab = a[i] - a[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(q - a[i - 1], ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f)); var pr = a[i - 1] + ab * t; float d = (pr - q).sqrMagnitude; if (d < bd) { bd = d; best = pr; } } return best; }
  var arr = new JArray(); int flut = 0, ent = 0, sob = 0, frenteOk = 0, bateOutro = 0; var quais = new System.Collections.Generic.List<string>(); float pior = 0, piorEnt = 0;
  var casas = raiz.Cast<Transform>().ToList(); Physics.SyncTransforms();
  foreach (var c in casas) {
    var rs = c.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("LOD0_")).ToArray();
    var mf = rs.Select(r => r.GetComponent<MeshFilter>()).ToArray();
    var mn = Vector3.positiveInfinity; var mx = Vector3.negativeInfinity;
    foreach (var f in mf) { var b = f.sharedMesh.bounds; for (int k = 0; k < 8; k++) { var p = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z); var l = c.InverseTransformPoint(f.transform.TransformPoint(p)); mn = Vector3.Min(mn, l); mx = Vector3.Max(mx, l); } }
    // embasamento: 9 raios no chão sob a pegada do corpo (ignora a própria casa) → vão/enterro da base
    float baseY = c.position.y; float maxVao = 0, maxEnt = 0;
    for (int ix = 0; ix <= 2; ix++) for (int iz = 0; iz <= 2; iz++) {
      var l = new Vector3(Mathf.Lerp(mn.x + 0.4f, mx.x - 0.4f, ix / 2f), 0, Mathf.Lerp(mn.z + 0.4f, mx.z - 0.4f, iz / 2f)); var w = c.TransformPoint(l); w.y = baseY + 60;
      var h = Physics.RaycastAll(w, Vector3.down, 200, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance).FirstOrDefault(x => !x.collider.transform.IsChildOf(raiz));
      if (!h.collider) continue; float d = baseY - h.point.y; if (d > maxVao) maxVao = d; if (-d > maxEnt) maxEnt = -d; }
    if (maxVao > 0.39f) flut++; if (maxEnt > 0.20f) ent++; pior = Mathf.Max(pior, maxVao); piorEnt = Mathf.Max(piorEnt, maxEnt);
    // sobreposição: caixa orientada da casa (LOD0, encolhida 0,15 m, de base+0,3 m ao topo) contra todos os colisores (caixa × malha funciona)
    { var lc = (mn + mx) / 2f; var he = (mx - mn) / 2f - new Vector3(0.15f, 0, 0.15f); var cw = c.TransformPoint(new Vector3(lc.x, (mn.y + 0.3f + mx.y) / 2f, lc.z)); he.y = (mx.y - mn.y - 0.3f) / 2f;
      var hits = Physics.OverlapBox(cw, he, c.rotation, ~0, QueryTriggerInteraction.Ignore).Where(o => !o.transform.IsChildOf(c)).ToList();
      var casa = hits.FirstOrDefault(o => o.transform.IsChildOf(raiz)); if (casa) { sob++; if (quais.Count < 25) quais.Add(c.name.Substring(14) + "×" + casa.transform.parent.name.Substring(14)); }
      var outro = hits.FirstOrDefault(o => { if (o.transform.IsChildOf(raiz)) return false; var nl = o.name.ToLowerInvariant(); return !(nl.Contains("chao") || nl.Contains("patamar") || nl.Contains("terreno") || o.bounds.size.x > 60f || o.bounds.size.z > 60f); });
      if (outro) { bateOutro++; if (quais.Count < 25) quais.Add(c.name.Substring(14) + "×" + outro.name); } }
    // frente: lado do pivô (fachada) aponta para a rua mais próxima?
    var centro = c.TransformPoint((mn + mx) / 2f); var fr = c.position - centro; fr.y = 0; var r2 = Rua(new Vector2(centro.x, centro.z)); var dr = new Vector3(r2.x - centro.x, 0, r2.y - centro.z);
    if (Vector3.Dot(fr.normalized, dr.normalized) > 0.6f) frenteOk++;
    var cantos = new JArray(); foreach (var (ax, az) in new[] { (mn.x, mn.z), (mx.x, mn.z), (mx.x, mx.z), (mn.x, mx.z) }) { var w = c.TransformPoint(new Vector3(ax, 0, az)); cantos.Add(new JArray(System.Math.Round(w.x, 3), System.Math.Round(w.z, 3))); }
    arr.Add(new JObject { ["nome"] = c.name, ["modelo"] = c.name.Split('_')[3], ["pe_fachada"] = new JArray(System.Math.Round(c.position.x, 3), System.Math.Round(c.position.y, 3), System.Math.Round(c.position.z, 3)), ["rotY"] = System.Math.Round(c.eulerAngles.y, 2), ["base_y"] = System.Math.Round(baseY, 3), ["altura_m"] = System.Math.Round(mx.y - mn.y, 2), ["cantos_xz"] = cantos });
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T13/casas_favela_pegadas.json", new JObject { ["sistema"] = "mundo Unity (x,z); cantos = pegada total da casa (inclui escada/varanda/vaso)", ["casas"] = arr }.ToString());
  return $"novas {casas.Count}, velhas restantes {velhas}, flutuando>0,39 {flut} (pior vão {pior:F2} m), base enterrada>0,20 {ent} (pior {piorEnt:F2} m), sobrepostas {sob}, frente p/ rua {frenteOk}/{casas.Count}, batem em outro objeto {bateOutro}: {string.Join("; ", quais)}";
} }

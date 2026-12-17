using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
// T14 v3 (21/10/2026), SÓ LEITURA. Acha TODOS os vãos no térreo dos prédios (porta de enrolar meio aberta, porta, recuo de loja):
// lugar onde, rente ao chão (0,5 m), a fachada é mais funda que a 2,4 m. Em cada vão: a cápsula do jogador entra a 6 m/s (a pé)
// e a 11 m/s (bike), de frente e a ±30°, e tenta sair; e também parada lá dentro do vão tenta sair para 8 lados.
// ARG: grupo0;grupo1
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_Centro/Terraco_*",
    "ReeloCityBairros/Bairro_LajeNova/Predio_*","ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Quarteirao*",
    "ReeloCityBairros/Bairro_Praca/Zeladoria*","ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pad = g.Substring(i + 1);
    if (pad.EndsWith("*")) { string pre = pad.TrimEnd('*'); foreach (Transform c in pai.transform) if (c.name.StartsWith(pre)) yield return c; }
    else { var t = pai.transform.Find(pad); if (t) yield return t; }
  }
  static GameObject GO; static CharacterController CC;
  static float Sair(Vector3 bate, Vector3[] dirs) {
    float sai = 0;
    foreach (var e in dirs) { GO.transform.position = bate; Physics.SyncTransforms(); for (int i = 0; i < 25; i++) CC.Move(e * 0.12f + Vector3.down * 0.35f); var dd = GO.transform.position - bate; dd.y = 0; sai = Mathf.Max(sai, dd.magnitude); if (sai > 1f) break; }
    return sai;
  }
  public static string Run() {
    var a = "@ARG@".Split(';'); int g0 = int.Parse(a[0]), g1 = int.Parse(a[1]); var t0 = System.DateTime.Now;
    GO = new GameObject("t14_cc_tmp"); GO.hideFlags = HideFlags.HideAndDontSave; GO.layer = 9;
    CC = GO.AddComponent<CharacterController>(); CC.radius = 0.32f; CC.height = 1.84f; CC.center = new Vector3(0, 0.92f, 0); CC.stepOffset = 0.2f; CC.slopeLimit = 50; CC.skinWidth = 0.02f; CC.minMoveDistance = 0;
    var sb = new StringBuilder(); int nV = 0, nS = 0, nP = 0, nU = 0;
    for (int gi = g0; gi <= g1; gi++) foreach (var u in Unidades(Grupos[gi]).ToList()) {
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray(); if (cols.Length == 0) continue;
      var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds); if (b.size.y < 2.2f) continue; nU++;
      var set = new HashSet<Collider>(cols);
      foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
        var t = Vector3.Cross(Vector3.up, n); float en = Mathf.Abs(n.x) * b.extents.x + Mathf.Abs(n.z) * b.extents.z, et = Mathf.Abs(t.x) * b.extents.x + Mathf.Abs(t.z) * b.extents.z;
        var c0 = new Vector3(b.center.x, 0, b.center.z) + n * (en + 3f);
        // perfil: profundidade da fachada a 0,5 m e a 2,4 m acima do chão local
        var vaos = new List<(float s, float y, float prof, float face)>();
        for (float s = -et; s <= et; s += 0.5f) {
          var o = c0 + t * s; if (!Physics.Raycast(new Vector3(o.x, b.min.y + 2.5f, o.z), Vector3.down, out var hc, 8f, MASK, QueryTriggerInteraction.Ignore)) continue;
          float y = hc.point.y;
          float D(float h) { float best = 99f; foreach (var hh in Physics.RaycastAll(new Vector3(o.x, y + h, o.z), -n, en * 2f + 6f, MASK, QueryTriggerInteraction.Ignore)) if (set.Contains(hh.collider) && hh.distance < best) best = hh.distance; return best; }
          float d05 = D(0.5f), d10 = D(1.0f), d24 = D(2.4f);
          if (d24 < 6f && d05 > d24 + 0.4f && d10 > d24 + 0.4f) vaos.Add((s, y, Mathf.Min(d05, d10) - d24, d24));
        }
        // junta vãos vizinhos
        for (int i = 0; i < vaos.Count;) {
          int j = i; while (j + 1 < vaos.Count && vaos[j + 1].s - vaos[j].s < 0.75f) j++;
          float sMid = (vaos[i].s + vaos[j].s) * 0.5f, larg = vaos[j].s - vaos[i].s + 0.5f; float face = vaos.Skip(i).Take(j - i + 1).Min(x => x.face); float prof = vaos.Skip(i).Take(j - i + 1).Max(x => Mathf.Min(x.prof, 4f));
          i = j + 1; if (larg < 0.7f) continue; nV++;
          var porta = c0 + t * sMid - n * face; // ponto na linha da fachada (2,4 m) em frente ao vão
          foreach (var ang in new[] { 0f, 30f, -30f }) foreach (var passo in new[] { 0.12f, 0.22f }) {
            var m = Quaternion.Euler(0, ang, 0) * (-n);
            var ini = porta - m * 3f; if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 2.5f, ini.z), Vector3.down, out var h2, 8f, MASK, QueryTriggerInteraction.Ignore)) continue; ini.y = h2.point.y + 0.03f;
            if (Physics.CheckCapsule(ini + Vector3.up * 0.34f, ini + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) continue;
            nS++; GO.transform.position = ini; Physics.SyncTransforms(); int enc = 0;
            for (int k = 0; k < 80; k++) { var an = GO.transform.position; CC.Move(m * passo + Vector3.down * 0.35f); var mv = GO.transform.position - an; mv.y = 0; if (mv.magnitude < 0.03f) { if (++enc >= 6) break; } else enc = 0; }
            var bate = GO.transform.position; var lado = Vector3.Cross(Vector3.up, m);
            float sai = Sair(bate, new[] { -m, lado, -lado, (-m + lado).normalized, (-m - lado).normalized });
            float dentro = Vector3.Dot(bate - porta, -n);   // >0: entrou no vão
            if (sai < 0.25f) { nP++; sb.AppendLine($"PRESO {Caminho(u)} vao s={sMid:F1} larg={larg:F1} prof={prof:F1} a{ang:F0} v{passo / 0.02f:F0} pos=({bate.x:F2};{bate.y:F2};{bate.z:F2}) dentro={dentro:F2} sai={sai:F2}"); }
            else if (ang == 0 && passo > 0.2f) sb.AppendLine($"ok {Caminho(u)} vao s={sMid:F1} larg={larg:F1} prof={prof:F1} porta=({porta.x:F2};{porta.z:F2}) n=({n.x:F0},{n.z:F0}) bate=({bate.x:F2};{bate.y:F2};{bate.z:F2}) dentro={dentro:F2} sai={sai:F2}");
          }
          // parado dentro do vão (onde estava o jogador no print): 8 direções
          var pin = porta - n * Mathf.Min(prof * 0.5f + 0.2f, 1.2f);
          if (Physics.Raycast(new Vector3(pin.x, b.min.y + 2.3f, pin.z), Vector3.down, out var h3, 4f, MASK, QueryTriggerInteraction.Ignore)) {
            pin.y = h3.point.y + 0.03f;
            if (!Physics.CheckCapsule(pin + Vector3.up * 0.34f, pin + Vector3.up * 1.5f, 0.3f, MASK, QueryTriggerInteraction.Ignore)) {
              nS++; float sai = Sair(pin, Enumerable.Range(0, 8).Select(k => Quaternion.Euler(0, k * 45, 0) * Vector3.forward).ToArray());
              if (sai < 0.25f) { nP++; sb.AppendLine($"PRESO_DENTRO {Caminho(u)} vao s={sMid:F1} pos=({pin.x:F2};{pin.y:F2};{pin.z:F2}) sai={sai:F2}"); }
            }
          }
        }
      }
    }
    Object.DestroyImmediate(GO);
    var cab = $"grupos={g0}-{g1} unidades={nU} vaos_no_terreo={nV} sondas={nS} PRESOS={nP} tempo={(System.DateTime.Now - t0).TotalSeconds:F0}s";
    System.IO.File.WriteAllText(PASTA + $"v3/portas_{g0}-{g1}.txt", cab + "\n" + sb.ToString());
    return cab + " | " + string.Join(" | ", sb.ToString().Split('\n').Where(l => l.StartsWith("PRESO")).Take(15)).Replace("\"", "'");
  }
}

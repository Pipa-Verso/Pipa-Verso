// T04 v3: verificação (só leitura). Malha fechada, espessura medida na MALHA (raio x triângulo), cápsulas do jogador/NPC, NavMesh.
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool RayTri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t) {
    t = 0; var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) return false;
    float inv = 1 / det; var s = o - a; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) return false; var q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q) * inv; if (v < 0 || u + v > 1) return false;
    t = Vector3.Dot(e2, q) * inv; return t >= 0; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04");
    sb.AppendLine($"Guias_meio_fio existe: {GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Guias_meio_fio") != null}; peças em Vila_Muros_T04: {raiz.transform.childCount} ({string.Join(", ", raiz.transform.Cast<Transform>().Select(t => t.name))}); NavMeshObstacle nelas: {raiz.GetComponentsInChildren<NavMeshObstacle>().Length}");
    // jogador e NPC: medidas reais dos CharacterController / NavMeshAgent da cena (se houver), senão padrão
    float rJ = 0.3f, hJ = 1.8f; var jog = GameObject.FindWithTag("Player"); if (jog && jog.GetComponent<CharacterController>()) { var cc = jog.GetComponent<CharacterController>(); rJ = cc.radius; hJ = cc.height; }
    sb.AppendLine($"cápsula do jogador: raio {rJ:F2} altura {hJ:F2} ({(jog ? jog.name : "padrão")}); NPC: raio 0,30 altura 1,70 (NavegacaoNpc)");
    int capsTot = 0, capsBloq = 0, castTot = 0, castBloq = 0, navTot = 0, navBloq = 0;
    foreach (Transform t in raiz.transform) {
      var mf = t.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var v = m.vertices; var tri = m.triangles; var M = t.localToWorldMatrix;
      // malha fechada: cada aresta (vértices soldados a 0,1 mm) em exatamente 2 triângulos
      var key = new Dictionary<Vector3Int, int>(); int[] id = v.Select(q => { var k = Vector3Int.RoundToInt(q * 10000f); if (!key.TryGetValue(k, out var i)) { i = key.Count; key[k] = i; } return i; }).ToArray();
      var arestas = new Dictionary<(int, int), int>(); int deg = 0;
      for (int i = 0; i < tri.Length; i += 3) { if (Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]).magnitude < 1e-7f) deg++;
        for (int k = 0; k < 3; k++) { int a = id[tri[i + k]], b = id[tri[i + (k + 1) % 3]]; var e = a < b ? (a, b) : (b, a); arestas[e] = arestas.TryGetValue(e, out var n) ? n + 1 : 1; } }
      int abertas = arestas.Count(e => e.Value != 2);
      // espessura na malha (submalha 0 = corpo; 1 = capa): raio horizontal perpendicular ao trecho, no meio de cada colisor
      var cols = t.GetComponents<BoxCollider>(); var esp = new List<string>();
      var wv = v.Select(q => M.MultiplyPoint3x4(q)).ToArray(); var t0 = m.GetTriangles(0); var t1 = m.GetTriangles(1);
      foreach (var bc in cols) {
        var b = bc.bounds; bool emX = b.size.x < b.size.z; var dir = emX ? Vector3.right : Vector3.forward;
        foreach (var (sub, yy) in new[] { (t0, b.min.y + (b.size.y - 0.08f) * 0.5f), (t1, b.max.y - 0.03f) }) {
          var o = new Vector3(b.center.x, yy, b.center.z) - dir * 3f; var hits = new List<float>();
          for (int i = 0; i < sub.Length; i += 3) if (RayTri(o, dir, wv[sub[i]], wv[sub[i + 1]], wv[sub[i + 2]], out var tt) && tt < 6f) hits.Add(tt);
          esp.Add(hits.Count >= 2 ? $"{(hits.Max() - hits.Min()):F3}" : "?"); }
        // cápsulas: em 9 pontos ao longo do trecho, cápsula de pé atravessando o muro = sobreposta (bloqueada) e cápsula vindo de 1,2 m de cada lado = bate
        float L = emX ? b.size.z : b.size.x;
        for (int s = 1; s <= 9; s++) {
          var c = b.center + (emX ? Vector3.forward : Vector3.right) * (L * (s / 10f - 0.5f)); float y0 = b.min.y + 0.05f;
          foreach (var (r, h) in new[] { (rJ, hJ), (0.3f, 1.7f) }) {
            var p0 = new Vector3(c.x, y0 + r, c.z); var p1 = new Vector3(c.x, y0 + h - r, c.z);
            capsTot++; if (Physics.CheckCapsule(p0, p1, r, ~0, QueryTriggerInteraction.Ignore)) capsBloq++;
            foreach (var sg in new[] { -1f, 1f }) { castTot++; var off = dir * sg * (1.2f + (emX ? b.extents.x : b.extents.z));
              if (Physics.CapsuleCast(p0 + off, p1 + off, r, -dir * sg, 2.4f + 2 * (emX ? b.extents.x : b.extents.z), ~0, QueryTriggerInteraction.Ignore) ) castBloq++; } }
          // NavMesh: raio no NavMesh de um lado para o outro tem que bater (o NPC não atravessa)
          foreach (var sg in new[] { -1f, 1f }) { var a = new Vector3(c.x, b.min.y, c.z) + dir * sg * (1.0f + (emX ? b.extents.x : b.extents.z));
            if (!NavMesh.SamplePosition(a, out var ha, 0.6f, NavMesh.AllAreas)) continue; navTot++;
            var alvo = new Vector3(c.x, b.min.y, c.z) - dir * sg * (1.0f + (emX ? b.extents.x : b.extents.z));
            if (NavMesh.Raycast(ha.position, alvo, out var hr, NavMesh.AllAreas)) navBloq++; }
        }
      }
      var r0 = t.GetComponent<Renderer>(); sb.AppendLine($"{t.name}: tris={tri.Length / 3} arestas_abertas={abertas} degenerados={deg} colisores={cols.Length} espessura medida na malha (corpo/capa por trecho) = {string.Join(" ; ", Enumerable.Range(0, esp.Count / 2).Select(i => esp[2 * i] + "/" + esp[2 * i + 1]))} mats={string.Join(",", r0.sharedMaterials.Select(x => x.name))}");
    }
    sb.AppendLine($"cápsulas de pé atravessando o muro (jogador e NPC): {capsBloq}/{capsTot} bloqueadas");
    sb.AppendLine($"cápsulas andando contra o muro dos dois lados (CapsuleCast): {castBloq}/{castTot} batem");
    sb.AppendLine($"NavMesh.Raycast de um lado ao outro (onde há NavMesh do lado de partida): {navBloq}/{navTot} bloqueados");
    // NavMesh dentro dos muros (antes: (37; 3,1; -11,6) era navegável dentro do muro do canteiro)
    foreach (var p in new[] { new Vector3(37, 3.1f, -11.6f), new Vector3(30, 3.1f, -11.6f), new Vector3(22.1f, 3.1f, 8f), new Vector3(51.9f, 3.1f, 8f), new Vector3(37, 3.1f, -7.9f), new Vector3(37, 3.1f, 23.9f), new Vector3(-46.2f, 6.1f, -30), new Vector3(0, 13.1f, -96.2f), new Vector3(14.2f, 13.1f, -88f), new Vector3(17.925f, 11.6f, 34f), new Vector3(8.925f, 8.8f, 34f) }) {
      bool ok = NavMesh.SamplePosition(p, out var h, 0.08f, NavMesh.AllAreas); sb.AppendLine($"NavMesh DENTRO do muro em {p:F2}: {(ok ? "SIM (ERRO) " + h.position.ToString("F2") : "não")}"); }
    // caminho de dentro do campinho para fora (o muro original é fechado)
    if (NavMesh.SamplePosition(new Vector3(37, 3.1f, 8), out var hi, 1f, NavMesh.AllAreas) && NavMesh.SamplePosition(new Vector3(37, 3.1f, 30f), out var he, 3f, NavMesh.AllAreas)) {
      var path = new NavMeshPath(); NavMesh.CalculatePath(hi.position, he.position, NavMesh.AllAreas, path);
      sb.AppendLine($"caminho NavMesh campinho (37;8) -> fora {he.position:F1}: {path.status} (cantos {path.corners.Length}, fim {(path.corners.Length > 0 ? path.corners.Last().ToString("F1") : "-")})"); }
    else sb.AppendLine("sem NavMesh no centro do campinho ou fora");
    // jogador no telhado andando contra a platibanda
    foreach (var (o, d) in new[] { (new Vector3(19.5f, 11.6f, 34f), Vector3.left), (new Vector3(10.5f, 8.8f, 34f), Vector3.left) }) {
      bool bate = Physics.CapsuleCast(o + Vector3.up * (rJ + 0.05f), o + Vector3.up * (hJ - rJ), rJ, d, out var hh, 3f, ~0, QueryTriggerInteraction.Ignore);
      sb.AppendLine($"jogador no telhado em {o:F2} andando para oeste: {(bate ? $"bate em {P(hh.collider.transform).Replace("ReeloCityBairros/Bairro_Vila/", "")} a {hh.distance:F2} m" : "NÃO bate")}"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/v3_verificacao.txt", sb.ToString());
    return sb.ToString();
  }
}

// G1 (20/10/2026): leitura pura (não grava a cena). Grade 0,5 m da Laje Nova por raio vertical: o que está por cima do chão.
// classe 1 = chão LN (Chao_Nivel_Baixo/Patamar_Medio/Patamar_Alto, só o topo LN_piso), 2 = rua/calçada (MalhaViaria), 3 = casa/prédio, 4 = outro obstáculo
// Sai em tools/agentes_20-10/G1/dados/grade.bin (int nx, nz, float x0, z0, passo; por célula: byte classe, float y, float ny) + obst.tsv (objetos sem colisor)
using UnityEngine; using UnityEditor; using System.IO; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  const float x0 = -185, z0 = 205, P = 0.5f; const int nx = 700, nz = 480;
  var chaoNomes = new HashSet<string> { "Chao_Nivel_Baixo", "Patamar_Medio", "Patamar_Alto" };
  var cache = new Dictionary<Collider, byte>(); var cont = new int[6]; var nomesObst = new Dictionary<string, int>();
  Physics.SyncTransforms();
  byte Cls(Collider c) {
    if (cache.TryGetValue(c, out var b)) return b;
    var t = c.transform; string cam = t.name; var p = t.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; }
    if (chaoNomes.Contains(t.name) && cam.Contains("Bairro_LajeNova")) b = 1;
    else if (cam.Contains("MalhaViaria") || cam.Contains("LN_R1")) b = 2;
    else if (cam.Contains("CasasNovas") || cam.Contains("Predio") || cam.Contains("Casa") || cam.Contains("Loja") || cam.Contains("Venda_") || cam.Contains("Quiosque") || cam.Contains("Shop")) b = 3;
    else if (t.name.StartsWith("Arvore") || cam.Contains("Bandeirinhas") || cam.Contains("Lona_") || cam.Contains("Fios") || cam.Contains("Rabiola") || cam.Contains("Tenis")) b = 5;
    else b = 4;
    if (b == 4) { var k = cam.Length > 90 ? cam.Substring(0, 90) : cam; nomesObst[k] = 0; }
    cache[c] = b; return b;
  }
  var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(nx); w.Write(nz); w.Write(x0); w.Write(z0); w.Write(P);
  for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) {
    float x = x0 + (i + 0.5f) * P, z = z0 + (j + 0.5f) * P; byte cl = 0; float y = -999, ny = 0;
    float y0 = 90; RaycastHit h = default; bool ok = false; int arv = 0;
    for (int it = 0; it < 6; it++) { ok = Physics.Raycast(new Vector3(x, y0, z), Vector3.down, out h, 200, ~0, QueryTriggerInteraction.Ignore); if (!ok) break; if (Cls(h.collider) != 5) break; arv = 1; y0 = h.point.y - 0.02f; }
    if (ok) {
      cl = Cls(h.collider); if (cl == 5) cl = 4; y = h.point.y; ny = h.normal.y;
      if (cl == 1) { // topo LN_piso? (submalha 0)
        var mc = h.collider as MeshCollider; if (mc && mc.sharedMesh && mc.sharedMesh.subMeshCount > 1 && h.triangleIndex >= 0) {
          var sm = mc.sharedMesh.GetSubMesh(1); int t3 = h.triangleIndex * 3; if (t3 >= sm.indexStart && t3 < sm.indexStart + sm.indexCount) cl = 4; } }
    }
    cont[cl]++; w.Write((byte)(cl | (arv << 4))); w.Write(y); w.Write(ny);
  }
  var d = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/G1/dados/";
  File.WriteAllBytes(d + "grade.bin", ms.ToArray());
  // objetos sem colisor no bairro (vasos, árvores, postes...): pegada XZ dos renderers pequenos
  var sb = new StringBuilder();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    var b = r.bounds; if (b.center.x < x0 || b.center.x > x0 + nx * P || b.center.z < z0 || b.center.z > z0 + nz * P) continue;
    if (b.size.x > 14 || b.size.z > 14 || b.size.y < 0.15f) continue; if (r.GetComponentInParent<Collider>() != null && r.GetComponent<Collider>() != null) continue;
    var t = r.transform; string cam = t.name; var p = t.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; }
    if (cam.Contains("Fios") || cam.Contains("Ramal") || cam.Contains("Cabo") || cam.Contains("LOD1") || cam.Contains("Longe")) continue;
    sb.AppendLine($"{cam}\t{b.min.x:F2}\t{b.min.y:F2}\t{b.min.z:F2}\t{b.max.x:F2}\t{b.max.y:F2}\t{b.max.z:F2}");
  }
  File.WriteAllText(d + "obst.tsv", sb.ToString());
  var sb2 = new StringBuilder(); foreach (var k in nomesObst.Keys) sb2.AppendLine(k); File.WriteAllText(d + "classe4.txt", sb2.ToString());
  return $"grade {nx}x{nz} chao={cont[1]} rua={cont[2]} casa={cont[3]} outro={cont[4]} nada={cont[0]}";
} }

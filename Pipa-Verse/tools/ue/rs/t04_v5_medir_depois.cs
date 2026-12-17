// T04 v5 (26/10/2026): MEDIÇÃO (só leitura, não grava a cena) dos muros do campinho da Vila. ARG = rótulo (antes_v5 | depois_v5)
// 1) espessura do corpo e da capa medida na MALHA (raio contra os triângulos, meio de cada trecho) + posição das faces de dentro/fora;
// 2) colisores (base/topo); 3) cápsula do jogador (r 0,30 h 1,80) e do NPC (r 0,30 h 1,70): CheckCapsule atravessando o muro e
//    CapsuleCast de dentro para fora e de fora para dentro; 4) passagens: CapsuleCast pela rota da PeladaPES (dentro -> fora) livre;
// 5) NavMesh: dentro do muro, NavMesh.Raycast através do muro, caminho centro -> fora pelas passagens, cobertura da Vila (grade 10 m).
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "depois_v5";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/";
  const float PZ = 7.9f;
  // interseções de uma reta (o + d*t) com os triângulos da malha (mundo)
  static List<float> Cortes(MeshFilter mf, Vector3 o, Vector3 d) {
    var r = new List<float>(); var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var M = mf.transform.localToWorldMatrix;
    var w = v.Select(q => M.MultiplyPoint3x4(q)).ToArray();
    for (int i = 0; i < t.Length; i += 3) { var a = w[t[i]]; var b = w[t[i + 1]]; var c = w[t[i + 2]];
      var e1 = b - a; var e2 = c - a; var p = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, p); if (Mathf.Abs(det) < 1e-9f) continue;
      float inv = 1f / det; var s = o - a; float u = Vector3.Dot(s, p) * inv; if (u < 0 || u > 1) continue; var q2 = Vector3.Cross(s, e1);
      float vv = Vector3.Dot(d, q2) * inv; if (vv < 0 || u + vv > 1) continue; r.Add(Vector3.Dot(e2, q2) * inv); }
    return r; }
  static int Cobertura(int mask) { int com = 0; for (float x = -150; x <= 150; x += 10) for (float z = -250; z <= 130; z += 10) {
      if (!Physics.Raycast(new Vector3(x, 60, z), Vector3.down, out var h, 120f, mask, QueryTriggerInteraction.Ignore) || Vector3.Dot(h.normal, Vector3.up) < 0.9f) continue;
      if (NavMesh.SamplePosition(h.point, out var n, 1f, NavMesh.AllAreas)) com++; } return com; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO: play/compilando";
    Physics.SyncTransforms(); var sb = new System.Text.StringBuilder(); sb.AppendLine($"T04 v5 medição [{ARG}] {System.DateTime.Now:dd/MM HH:mm}");
    var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04"); if (!raiz) return "ABORTADO: sem Vila_Muros_T04";
    var mN = raiz.transform.Find("Muro_Campinho_Norte").GetComponent<MeshFilter>(); var mS = raiz.transform.Find("Muro_Campinho_Sul").GetComponent<MeshFilter>();
    foreach (var mf in new[] { mN, mS }) { sb.AppendLine($"{mf.name}: pos {mf.transform.position:F3} malha '{mf.sharedMesh.name}' {mf.sharedMesh.vertexCount} vért {mf.sharedMesh.triangles.Length / 3} tris, limites {mf.GetComponent<Renderer>().bounds.min:F3}..{mf.GetComponent<Renderer>().bounds.max:F3}");
      foreach (var bc in mf.GetComponents<BoxCollider>()) sb.AppendLine($"   BoxCollider {bc.bounds.min:F3}..{bc.bounds.max:F3}");
      foreach (Transform ch in mf.transform) sb.AppendLine("   filho " + ch.name); }
    foreach (Transform ch in raiz.transform) sb.AppendLine($"  peça/marcador {ch.name} pos {ch.position:F3} escala {ch.localScale:F2}");
    // trechos: (nome, malha, ponto do eixo aproximado, direção perpendicular ao muro apontando para FORA do campo)
    var tr = new (string n, MeshFilter mf, Vector3 p, Vector3 fora)[] {
      ("Oeste-norte (x 22, z 16,3)", mN, new Vector3(22.1f, 0, 16.3f), Vector3.left), ("Norte (z 24, x 37)", mN, new Vector3(37f, 0, 23.9f), Vector3.forward),
      ("Leste-norte (x 52, z 16,3)", mN, new Vector3(51.9f, 0, 16.3f), Vector3.right), ("Leste-sul (x 52, z -0,3)", mS, new Vector3(51.9f, 0, -0.3f), Vector3.right),
      ("Sul = muro do canteiro (z -8, x 37)", mS, new Vector3(37f, 0, -7.9f), Vector3.back), ("Oeste-sul (x 22, z -0,3)", mS, new Vector3(22.1f, 0, -0.3f), Vector3.back * 0 + Vector3.left) };
    sb.AppendLine("\n[1] ESPESSURA NA MALHA (raio contra os triângulos)  corpo a 0,60 m do chão | capa no meio da capa | face de DENTRO / de FORA");
    foreach (var (n, mf, p, fora) in tr) {
      string lin = $"  {n,-36}";
      foreach (var (rot, y) in new[] { ("corpo", 3.60f), ("capa", 4.27f) }) {
        var o = new Vector3(p.x, y, p.z) - fora * 1.5f; var ts = Cortes(mf, o, fora).Where(t => t > 0.5f && t < 2.5f).OrderBy(t => t).ToList();
        if (ts.Count < 2) { lin += $" {rot}=SEM CORTE"; continue; }
        var dentro = o + fora * ts.First(); var foraP = o + fora * ts.Last(); float e = ts.Last() - ts.First();
        float cd = Mathf.Abs(fora.x) > 0 ? dentro.x : dentro.z, cf = Mathf.Abs(fora.x) > 0 ? foraP.x : foraP.z;
        lin += $" {rot}={e:F3} m (dentro {cd:F3} / fora {cf:F3})"; }
      sb.AppendLine(lin); }
    // [2] cápsulas
    sb.AppendLine("\n[2] CÁPSULAS (jogador r 0,30 h 1,80; NPC r 0,30 h 1,70), chão y 3,00");
    int ckOk = 0, ckN = 0, ccOk = 0, ccN = 0; var falhas = new List<string>();
    foreach (var (n, mf, p, fora) in tr) foreach (float off in new[] { -3f, -1.5f, 0f, 1.5f, 3f }) foreach (float hgt in new[] { 1.8f, 1.7f }) {
      var lado = new Vector3(fora.z, 0, -fora.x); var c = new Vector3(p.x, 3.0f, p.z) + lado * off;
      // de pé em cima do eixo do muro
      ckN++; if (Physics.CheckCapsule(c + Vector3.up * 0.30f, c + Vector3.up * (hgt - 0.30f), 0.30f, ~0, QueryTriggerInteraction.Ignore)) ckOk++; else falhas.Add($"CheckCapsule livre em {c:F2} ({n})");
      foreach (var dir in new[] { fora, -fora }) { var ini = c - dir * 1.5f; ccN++;
        if (Physics.CapsuleCast(ini + Vector3.up * 0.35f, ini + Vector3.up * (hgt - 0.30f), 0.30f, dir, out var h, 3f, ~0, QueryTriggerInteraction.Ignore) && h.collider.transform.IsChildOf(raiz.transform) && h.distance < 1.5f) ccOk++;
        else falhas.Add($"CapsuleCast de {ini:F2} para {dir} não bateu no muro ({n})"); } }
    sb.AppendLine($"  cápsula de pé atravessando o muro: {ckOk}/{ckN} bloqueadas; CapsuleCast contra o muro (dentro->fora e fora->dentro): {ccOk}/{ccN} batem");
    foreach (var f in falhas.Take(12)) sb.AppendLine("   FALHA " + f);
    // [3] passagens (rota da PeladaPES: marcador ± 1,2 m e saída a 3 m)
    sb.AppendLine("\n[3] PASSAGENS (CapsuleCast pela rota dentro -> fora da PeladaPES, r 0,30 h 1,80; corpo do muro medido ao longo do vão)");
    foreach (var nm in new[] { "Passagem_Campinho_Oeste", "Passagem_Campinho_Leste" }) { var mk = raiz.transform.Find(nm); if (!mk) { sb.AppendLine("  " + nm + " NÃO ACHADO"); continue; }
      var f = mk.forward; f.y = 0; f.Normalize(); var dentro = mk.position - f * 1.2f; var saida = mk.position + f * 3.0f;
      foreach (float dz in new[] { -0.4f, 0f, 0.4f }) { var a = dentro + Vector3.forward * dz; bool bate = Physics.CapsuleCast(a + Vector3.up * 0.35f, a + Vector3.up * 1.5f, 0.30f, f, out var h, (saida - dentro).magnitude, ~0, QueryTriggerInteraction.Ignore);
        sb.AppendLine($"  {nm} desvio z {dz:+0.0;-0.0}: {(bate ? "BATEU em " + h.collider.name + " a " + h.distance.ToString("F2") : "livre")}"); }
      // largura livre do vão no corpo (y 3,6): raios em z a partir do centro do vão, no eixo do muro
      var eixo = new Vector3(mk.position.x, 3.6f, PZ); float zs = Physics.Raycast(eixo, Vector3.back, out var h1, 3f) ? h1.distance : 9, zn = Physics.Raycast(eixo, Vector3.forward, out var h2, 3f) ? h2.distance : 9;
      sb.AppendLine($"  {nm}: vão livre no eixo do muro (colisor) = {zs + zn:F3} m (z {PZ - zs:F3}..{PZ + zn:F3})");
      float ms = 9, mnn = 9; foreach (var mf in new[] { mN, mS }) { var ts = Cortes(mf, eixo, Vector3.back).Where(t => t > 0).ToList(); if (ts.Count > 0) ms = Mathf.Min(ms, ts.Min()); var tn = Cortes(mf, eixo, Vector3.forward).Where(t => t > 0).ToList(); if (tn.Count > 0) mnn = Mathf.Min(mnn, tn.Min()); }
      var eixoC = new Vector3(mk.position.x, 4.27f, PZ); float cs2 = 9, cn2 = 9; foreach (var mf in new[] { mN, mS }) { var ts = Cortes(mf, eixoC, Vector3.back).Where(t => t > 0).ToList(); if (ts.Count > 0) cs2 = Mathf.Min(cs2, ts.Min()); var tn = Cortes(mf, eixoC, Vector3.forward).Where(t => t > 0).ToList(); if (tn.Count > 0) cn2 = Mathf.Min(cn2, tn.Min()); }
      sb.AppendLine($"  {nm}: vão na MALHA: corpo {ms + mnn:F3} m, entre as capas {cs2 + cn2:F3} m"); }
    // [4] NavMesh
    sb.AppendLine("\n[4] NAVMESH");
    foreach (var (n, mf, p, fora) in tr) { var c = new Vector3(p.x, 3.05f, p.z); bool no = NavMesh.SamplePosition(c, out var hh, 0.12f, NavMesh.AllAreas);
      bool bloq = NavMesh.Raycast(c - fora * 1.2f, c + fora * 1.2f, out var hr, NavMesh.AllAreas);
      sb.AppendLine($"  {n,-36} NavMesh dentro do muro (r 0,12): {(no ? "SIM " + hh.position.ToString("F2") : "não")}; NavMesh.Raycast através: {(bloq ? "bloqueado em " + hr.position.ToString("F2") : "PASSA")}"); }
    var path = new NavMeshPath(); NavMesh.SamplePosition(new Vector3(37, 3.05f, 8), out var a0, 1f, NavMesh.AllAreas);
    foreach (var (dst, n) in new[] { (new Vector3(18f, 3.05f, 7.9f), "fora oeste (18; 7,9)"), (new Vector3(56f, 3.05f, 7.9f), "fora leste (56; 7,9)"), (new Vector3(37f, 3.05f, -9.6f), "canteiro (37; -9,6)") }) {
      bool s2 = NavMesh.SamplePosition(dst, out var b0, 1.5f, NavMesh.AllAreas); if (!s2) { sb.AppendLine("  destino " + n + " sem NavMesh"); continue; }
      NavMesh.CalculatePath(a0.position, b0.position, NavMesh.AllAreas, path); float L = 0; for (int i = 1; i < path.corners.Length; i++) L += Vector3.Distance(path.corners[i - 1], path.corners[i]);
      sb.AppendLine($"  caminho centro do campinho -> {n}: {path.status}, {L:F1} m, {path.corners.Length} cantos"); }
    var mask = (int)System.Type.GetType("PipaVerse.Tri, Assembly-CSharp").GetField("MascaraCenario").GetValue(null);
    sb.AppendLine($"  cobertura da Vila (grade 10 m, -150..150 × -250..130): {Cobertura(mask)} pontos com NavMesh");
    var nav = GameObject.Find("Navegacao").GetComponent<Unity.AI.Navigation.NavMeshSurface>(); var cam = AssetDatabase.GetAssetPath(nav.navMeshData);
    sb.AppendLine($"  {cam}: {new System.IO.FileInfo(System.IO.Path.GetFullPath(cam)).Length} bytes, {System.IO.File.GetLastWriteTime(System.IO.Path.GetFullPath(cam)):dd/MM HH:mm}");
    System.IO.File.WriteAllText(SAIDA + "v5_medicao_" + ARG + ".txt", sb.ToString());
    return sb.ToString();
  }
}

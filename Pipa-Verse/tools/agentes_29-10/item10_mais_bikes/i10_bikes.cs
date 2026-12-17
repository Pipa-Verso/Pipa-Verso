using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Text; using System.Collections.Generic;
// 29/10 ITEM 10 — mais BMX (prefabs aprovados Objetos/BMX/BMX_<cor>.prefab) paradas em fila de bicicletário em frente à
// Reelo Bikes. UM script: coloca, assenta o pneu na malha do chão (2 mm, medido por raio sob o vértice mais baixo de CADA
// roda), confere por triângulo (SAT caixa×triângulo) que nada entra em nada — também com a bike inclinada como no montar
// (2→38°) e o corpo do jogador no ponto onde o montar começa — e só então salva a cena. Vaga reprovada = não é criada.
// ARG: modo(simular|aplicar)|loja|x1,x2,...|z|dx;dz
// x (eixo do pedivela) e z em metros no espaço do marcador Pontos/loja_bikes_<loja> (x = direita, z = frente/rua);
// dx;dz = direção da roda da frente no mesmo espaço (1;0 = paralela à fachada, lado esquerdo virado para a rua).
public static class Script {
  const string D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item10_mais_bikes/";
  static readonly string[] CORES = { "Azul", "Vermelha", "Lilas", "Preta" };
  static bool NaoLod0(Renderer r) { var lg = r.GetComponentInParent<LODGroup>(true); if (!lg) return false; var ls = lg.GetLODs(); for (int i = 1; i < ls.Length; i++) if (ls[i].renderers.Contains(r) && !ls[0].renderers.Contains(r)) return true; return false; }
  // SAT caixa (centro 0, meia-medida h) × triângulo
  static bool TriCaixa(Vector3 a, Vector3 b, Vector3 c, Vector3 h) {
    var e = new[] { b - a, c - b, a - c }; var ax = new List<Vector3> { Vector3.right, Vector3.up, Vector3.forward, Vector3.Cross(e[0], e[1]) };
    foreach (var u in new[] { Vector3.right, Vector3.up, Vector3.forward }) foreach (var ed in e) ax.Add(Vector3.Cross(u, ed));
    foreach (var n in ax) { if (n.sqrMagnitude < 1e-12f) continue; float pa = Vector3.Dot(a, n), pb = Vector3.Dot(b, n), pc = Vector3.Dot(c, n);
      float r = h.x * Mathf.Abs(n.x) + h.y * Mathf.Abs(n.y) + h.z * Mathf.Abs(n.z);
      if (Mathf.Min(pa, Mathf.Min(pb, pc)) > r || Mathf.Max(pa, Mathf.Max(pb, pc)) < -r) return false; }
    return true; }
  static float Chao(Vector3 q, float refY, HashSet<Collider> fora) { float best = float.MinValue;
    foreach (var h in Physics.RaycastAll(q + Vector3.up * 0.6f, Vector3.down, 1.6f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) {
      if (fora.Contains(h.collider) || h.collider.GetComponentInParent<PipaVerse.Bicicleta>() != null) continue; if (h.point.y > refY + 0.4f) continue; best = Mathf.Max(best, h.point.y); }
    return best; }
  static bool Bary(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y) { y = 0; float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-10f) return false;
    float l1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, l2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, l3 = 1 - l1 - l2; if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) return false; y = l1 * a.y + l2 * b.y + l3 * c.y; return true; }
  // chão pela MALHA visível: triângulo virado para cima mais alto embaixo do ponto (até 12 cm acima dele)
  static float ChaoMalha(Vector3 p, IEnumerable<MeshRenderer> rs) { float best = float.MinValue;
    foreach (var r in rs) { if (r.bounds.min.x > p.x || r.bounds.max.x < p.x || r.bounds.min.z > p.z || r.bounds.max.z < p.z) continue; var mesh = r.GetComponent<MeshFilter>().sharedMesh; var M = r.transform.localToWorldMatrix; var vs = mesh.vertices; var id = mesh.triangles;
      for (int i = 0; i < id.Length; i += 3) { var a = M.MultiplyPoint3x4(vs[id[i]]); var b = M.MultiplyPoint3x4(vs[id[i + 1]]); var c = M.MultiplyPoint3x4(vs[id[i + 2]]);
        if (Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < p.x || Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > p.x || Mathf.Max(a.z, Mathf.Max(b.z, c.z)) < p.z || Mathf.Min(a.z, Mathf.Min(b.z, c.z)) > p.z) continue;
        if (Vector3.Cross(b - a, c - a).normalized.y < 0.6f) continue; if (Bary(a, b, c, p.x, p.z, out float y) && y < p.y + 0.12f && y > best) best = y; } }
    return best; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var a = "@ARG@".Split('|'); bool aplicar = a[0] == "aplicar"; string loja = a[1];
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var xs = a[2].Split(',').Select(t => float.Parse(t, ci)).ToArray(); int n = xs.Length; float z = float.Parse(a[3], ci);
    var dd = a[4].Split(';'); var dirLoc = new Vector3(float.Parse(dd[0], ci), 0f, float.Parse(dd[1], ci)).normalized;
    var sb = new StringBuilder(); Physics.SyncTransforms();
    var m = GameObject.Find("Pontos/loja_bikes_" + loja)?.transform; if (!m) return "sem marcador " + loja;
    var raiz = GameObject.Find("Bicicletas"); if (!raiz) return "sem Bicicletas";
    // apaga as que este script criou antes para esta loja (reaplicável, sem duplicar)
    int apagadas = 0; if (aplicar) for (int i = raiz.transform.childCount - 1; i >= 0; i--) { var c = raiz.transform.GetChild(i); if (c.name.Contains("_bicicletario_" + loja + "_")) { Object.DestroyImmediate(c.gameObject); apagadas++; } }
    Physics.SyncTransforms();
    var todos = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && !NaoLod0(r) && r.GetComponent<MeshFilter>()?.sharedMesh != null).ToArray();
    var criadas = new List<GameObject>(); var temp = new List<GameObject>();
    var dirW = m.TransformDirection(dirLoc); dirW.y = 0f; var yawRot = Quaternion.LookRotation(dirW.normalized, Vector3.up);
    int ok = 0;
    for (int k = 0; k < n; k++) {
      string cor = CORES[k % 4];
      var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/PipaVerse/Objetos/BMX/BMX_{cor}.prefab");
      var go = (GameObject)PrefabUtility.InstantiatePrefab(pf, raiz.transform);
      go.name = $"BMX_{cor}_bicicletario_{loja}_{k + 1}";
      var bike = go.GetComponent<PipaVerse.Bicicleta>(); var meuCol = new HashSet<Collider>(go.GetComponentsInChildren<Collider>());
      var alvo = m.position + m.right * xs[k] + m.forward * z;
      // rodas: centro local (z) pelas malhas
      var rodas = go.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("Wheel")).ToArray();
      go.transform.SetPositionAndRotation(alvo, yawRot); Physics.SyncTransforms();
      float zF = rodas.Max(r => go.transform.InverseTransformPoint(r.bounds.center).z), zT = rodas.Min(r => go.transform.InverseTransformPoint(r.bounds.center).z);
      var fw = yawRot * Vector3.forward;
      float yF = Chao(alvo + fw * zF, m.position.y, meuCol), yT = Chao(alvo + fw * zT, m.position.y, meuCol);
      if (yF < -1e5f || yT < -1e5f) { sb.AppendLine($"{go.name}: SEM CHÃO -> vaga recusada"); Object.DestroyImmediate(go); continue; }
      float pitch = Mathf.Atan2(yF - yT, zF - zT) * Mathf.Rad2Deg; float t = -zT / (zF - zT); alvo.y = Mathf.Lerp(yT, yF, t);
      var rot = Quaternion.AngleAxis(-pitch, yawRot * Vector3.right) * yawRot * Quaternion.Euler(0f, 0f, PipaVerse.Bicicleta.INCLINACAO_PARADA);
      go.transform.SetPositionAndRotation(alvo, rot); Physics.SyncTransforms();
      // encosta: vértice mais baixo de cada roda × chão embaixo dele
      float[] folga = new float[rodas.Length];
      for (int pass = 0; pass < 2; pass++) {
        for (int i = 0; i < rodas.Length; i++) { var M = rodas[i].transform.localToWorldMatrix; float my = 99f; Vector3 pt = Vector3.zero;
          foreach (var v in rodas[i].GetComponent<MeshFilter>().sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < my) { my = w.y; pt = w; } }
          folga[i] = my - Chao(pt, m.position.y, meuCol); }
        if (pass == 0) { go.transform.position -= Vector3.up * (folga.Min() - 0.002f); Physics.SyncTransforms(); } }
      var arred = todos.Where(r => !go.GetComponentsInChildren<Renderer>().Contains(r) && r.bounds.Intersects(new Bounds(go.transform.position, new Vector3(3f, 1.5f, 3f)))).ToList();
      float[] folgaM = new float[rodas.Length];
      for (int i = 0; i < rodas.Length; i++) { var M = rodas[i].transform.localToWorldMatrix; float my = 99f; Vector3 pt = Vector3.zero;
        foreach (var v in rodas[i].GetComponent<MeshFilter>().sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); if (w.y < my) { my = w.y; pt = w; } }
        folgaM[i] = my - ChaoMalha(pt, arred); }
      string fr = string.Join(" ", rodas.Select((r, i) => $"{r.name}: raio {folga[i] * 1000:F1} mm / malha {folgaM[i] * 1000:F1} mm"));
      // caixa da bike (espaço local) pelas malhas
      var inv = go.transform.worldToLocalMatrix; var bmin = Vector3.one * 99f; var bmax = -Vector3.one * 99f;
      foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { var M = inv * r.transform.localToWorldMatrix; foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) { var w = M.MultiplyPoint3x4(v); bmin = Vector3.Min(bmin, w); bmax = Vector3.Max(bmax, w); } }
      var meusR = new HashSet<Renderer>(go.GetComponentsInChildren<Renderer>());
      // testes: parada (2°) e inclinada no montar (14/26/38° para a esquerda, em volta da linha das rodas no chão)
      var falhas = new List<string>();
      var outros = todos.Where(r => !meusR.Contains(r) && r.bounds.Intersects(new Bounds(go.transform.position + Vector3.up * 0.6f, new Vector3(3.2f, 1.6f, 3.2f)))).ToList();
      foreach (var cr in criadas) outros.AddRange(cr.GetComponentsInChildren<MeshRenderer>());
      foreach (var ang in new[] { 0f, 12f, 24f, 36f }) {
        var baseRot = go.transform.rotation * Quaternion.Euler(0f, 0f, ang); var piv = go.transform.position;
        var cLoc = new Vector3((bmin.x + bmax.x) / 2, (bmin.y + 0.03f + bmax.y) / 2, (bmin.z + bmax.z) / 2);
        var h = new Vector3((bmax.x - bmin.x) / 2 + 0.01f, (bmax.y - bmin.y - 0.03f) / 2 + 0.01f, (bmax.z - bmin.z) / 2 + 0.01f);
        var W2C = Matrix4x4.TRS(piv, baseRot, Vector3.one).inverse;
        foreach (var r in outros) { var mesh = r.GetComponent<MeshFilter>().sharedMesh; var M = W2C * r.transform.localToWorldMatrix; var vs = mesh.vertices; var id = mesh.triangles; bool bateu = false;
          var lb = r.bounds; // corte rápido
          var Mw = r.transform.localToWorldMatrix;
          for (int i = 0; i < id.Length && !bateu; i += 3) { var w1 = Mw.MultiplyPoint3x4(vs[id[i]]); var w2 = Mw.MultiplyPoint3x4(vs[id[i + 1]]); var w3 = Mw.MultiplyPoint3x4(vs[id[i + 2]]);
            // inclinada no montar o pneu continua no chão: o piso horizontal embaixo da bike não conta (degrau/meio-fio/poste contam)
            if (ang > 0f && Vector3.Cross(w2 - w1, w3 - w1).normalized.y > 0.6f && Mathf.Max(w1.y, Mathf.Max(w2.y, w3.y)) < piv.y + 0.05f) continue;
            var p1 = W2C.MultiplyPoint3x4(w1) - cLoc; var p2 = W2C.MultiplyPoint3x4(w2) - cLoc; var p3 = W2C.MultiplyPoint3x4(w3) - cLoc;
            if (Mathf.Min(p1.x, Mathf.Min(p2.x, p3.x)) > h.x || Mathf.Max(p1.x, Mathf.Max(p2.x, p3.x)) < -h.x || Mathf.Min(p1.y, Mathf.Min(p2.y, p3.y)) > h.y || Mathf.Max(p1.y, Mathf.Max(p2.y, p3.y)) < -h.y || Mathf.Min(p1.z, Mathf.Min(p2.z, p3.z)) > h.z || Mathf.Max(p1.z, Mathf.Max(p2.z, p3.z)) < -h.z) continue;
            if (TriCaixa(p1, p2, p3, h)) bateu = true; }
          if (bateu) falhas.Add($"incl+{ang + 2:F0}°×{r.name}"); }
        // colisores invisíveis também
        foreach (var c in Physics.OverlapBox(piv + baseRot * cLoc, h, baseRot, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (!meuCol.Contains(c) && !(c is MeshCollider && c.GetComponent<MeshRenderer>() != null) && !(ang > 0f && c.Raycast(new Ray(piv + Vector3.up * 0.5f, Vector3.down), out var hc, 1f) && hc.point.y < piv.y + 0.05f)) falhas.Add($"incl+{ang + 2:F0}°×col {c.name}");
      }
      // corpo do jogador onde o montar começa (Pedalar.LADO_MONTAR 0,22 à esq., 0,33 à frente; raio 0,32)
      var pl = go.transform.position - (yawRot * Vector3.right) * 0.22f + fw * 0.33f;
      foreach (var c in Physics.OverlapCapsule(pl + Vector3.up * 0.40f, pl + Vector3.up * 1.45f, 0.32f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) if (!meuCol.Contains(c)) falhas.Add("jogador×" + c.name);
      float folgaJog = Chao(pl, m.position.y, meuCol) - go.transform.position.y;
      // alcance do E (Pedalar.MaisPerto): ponto na frente da bike de onde o jogador chega
      bool montavel = bike != null && bike.enabled && go.activeInHierarchy && go.GetComponent<BoxCollider>() != null;
      falhas = falhas.Distinct().ToList();
      var lp = m.InverseTransformPoint(go.transform.position);
      sb.AppendLine($"{go.name}: loc x{lp.x:F2} z{lp.z:F2} y{go.transform.position.y:F3} caimento {pitch:F1}° | pneus {fr} | caixa {bmax - bmin:F2} | chão no lugar do jogador {folgaJog * 100:F0} cm | Bicicleta+colisor={montavel} | {(falhas.Count == 0 ? "LIVRE" : "BATE: " + string.Join(", ", falhas.Take(8)))}");
      if (falhas.Count == 0 && montavel && Mathf.Abs(folgaJog) < 0.25f && folga.Max() < 0.012f && folgaM.Min() > -0.0005f && folgaM.Max() < 0.012f) { criadas.Add(go); ok++; } else { sb.AppendLine("   -> vaga recusada"); temp.Add(go); }
    }
    foreach (var g in temp) Object.DestroyImmediate(g);
    sb.Insert(0, $"loja {loja}: {ok}/{n} vagas aprovadas (apagadas antes {apagadas})\n");
    if (!aplicar) { foreach (var g in criadas) Object.DestroyImmediate(g); sb.AppendLine("SIMULAÇÃO: nada salvo"); }
    else { var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); sb.AppendLine("cena salva=" + EditorSceneManager.SaveScene(cena)); }
    System.IO.File.AppendAllText(D + "log.txt", "\n=== " + System.DateTime.Now + " " + "@ARG@" + "\n" + sb);
    return sb.ToString();
  }
}

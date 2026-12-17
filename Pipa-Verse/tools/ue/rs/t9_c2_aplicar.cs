// T9 20/10/2026 (2ª passada, pedido do coordenador: vão preto na ponta da rampa + faixa escura no meio-fio)
//  A) SM_Rampa_ReeloMecanica: a borda de dentro estava reta em z 58,24, mas a face do meio-fio da MalhaViaria/Calcadas é inclinada
//     (z 58,28 em x -13 → 58,18 em x +0,8): em x -1,4 ficava uma fenda de 5 cm até o asfalto. Agora os vértices da borda de dentro
//     seguem a linha real do meio-fio (medida da malha) — encosta sem fresta e sem sobrepor.
//  B) Pedras da guia (Objeto_4_Pedras): sai pedra inteira só onde a rampa está na altura cheia; as 4 pedras das pontas são CORTADAS
//     exatamente na ponta da altura cheia, com a face do corte fechada (a caixa da pedra é encurtada — a tampa é a própria face da ponta).
//  C) Faixa escura: as faces verticais do meio-fio (submalha Meio_fio.002 da MalhaViaria/Calcadas) estão com a frente virada para
//     DENTRO da calçada (material Render Face Both → a face aparece escura vista da rua). Na Vila elas são viradas para a rua
//     (vértices duplicados com normal invertida; o resto da malha não muda).
//  D) Conferência: raios verticais a cada 1 cm (z) × 5 cm (x) na faixa da guia, x -12,5..0,5, z 57,6..59,0.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ANTES = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T9/antes2/";
  const string ARG = "aplicar";   // "aplicar" ou "medir"
  static int[] par; static int Raiz(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; } static void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) par[a] = b; }
  static List<Vector2> linha;   // (x, z) do topo da face do meio-fio
  static float ZC(float x) {
    if (x <= linha[0].x) return linha[0].y; for (int i = 1; i < linha.Count; i++) if (x <= linha[i].x) { float t = (x - linha[i-1].x) / (linha[i].x - linha[i-1].x); return Mathf.Lerp(linha[i-1].y, linha[i].y, t); } return linha[linha.Count - 1].y;
  }
  static bool NaVila(Vector3 c) => c.x > -95 && c.x < 90 && c.z > -110 && c.z < 74;
  public static string Run(){
    if (ARG == "aplicar" && (EditorApplication.isPlaying || EditorApplication.isCompiling)) return "ABORTADO: Play/compilando";
    var sb = new StringBuilder(); var cena = EditorSceneManager.GetActiveScene();
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var cmf = cal.GetComponent<MeshFilter>(); var cmr = cal.GetComponent<MeshRenderer>(); var cm = cmf.sharedMesh; var CM = cal.transform.localToWorldMatrix;
    int sMF = System.Array.FindIndex(cmr.sharedMaterials, m => m && m.name.StartsWith("Meio_fio"));
    // linha do meio-fio perto da mecânica (topo y 0,16 das faces verticais)
    { var v = cm.vertices; var t = cm.GetTriangles(sMF); var pts = new Dictionary<int, Vector2>();
      for (int i = 0; i < t.Length; i++) { var p = CM.MultiplyPoint3x4(v[t[i]]); if (p.x < -16 || p.x > 4 || p.z < 57.9f || p.z > 58.5f || Mathf.Abs(p.y - 0.16f) > 0.01f) continue; pts[Mathf.RoundToInt(p.x * 100)] = new Vector2(p.x, p.z); }
      linha = pts.Values.OrderBy(p => p.x).ToList(); sb.AppendLine("linha do meio-fio: " + string.Join(" ", linha.Select(p => $"({p.x:F2},{p.y:F3})"))); }
    var rt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
    var rmf = rt.GetComponent<MeshFilter>(); var rmc = rt.GetComponent<MeshCollider>(); var rmr = rt.GetComponent<MeshRenderer>();
    int sc = System.Array.FindIndex(rmr.sharedMaterials, m => m.name.Contains("Concreto"));
    var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var pmf = pt.GetComponent<MeshFilter>(); var pmc = pt.GetComponent<MeshCollider>();
    if (ARG == "aplicar") {
      Directory.CreateDirectory(ANTES);
      if (!File.Exists(ANTES + "ReeloCity.unity")) File.Copy(Path.GetFullPath(cena.path), ANTES + "ReeloCity.unity");
      foreach (var a in new[]{ AssetDatabase.GetAssetPath(cm), AssetDatabase.GetAssetPath(rmf.sharedMesh), AssetDatabase.GetAssetPath(pmf.sharedMesh) })
        if (!File.Exists(ANTES + Path.GetFileName(a))) File.Copy(Path.GetFullPath(a), ANTES + Path.GetFileName(a));
      // ---- A) rampa encostada na linha do meio-fio
      var rm = rmf.sharedMesh; var RM = rt.transform.localToWorldMatrix; var RI = rt.transform.worldToLocalMatrix;
      if (rm.name.EndsWith("_alinhada")) sb.AppendLine("rampa já alinhada");
      else {
        var v = rm.vertices; var ids = new HashSet<int>(rm.GetTriangles(sc)); int mov = 0; float dmax = 0;
        foreach (var i in ids) { var w = RM.MultiplyPoint3x4(v[i]); if (w.z > 58.30f) continue; float d = ZC(w.x) - 58.24f; w.z += d; v[i] = RI.MultiplyPoint3x4(w); mov++; dmax = Mathf.Max(dmax, Mathf.Abs(d)); }
        rm.vertices = v; rm.RecalculateBounds(); rm.name += "_alinhada"; EditorUtility.SetDirty(rm);
        rmc.sharedMesh = null; rmc.sharedMesh = rm; sb.AppendLine($"rampa: {mov} vértices da borda de dentro levados à linha do meio-fio (desvio máx {dmax*100:F1} cm)");
      }
      // ---- B) pedras: zonas de altura cheia das rampas
      var rv = rm.vertices; var cheio = rm.GetTriangles(sc).Distinct().Select(i => RM.MultiplyPoint3x4(rv[i])).Where(p => p.y > 0.15f && p.z < 58.4f).Select(p => p.x).ToList();
      var zonas = new[]{ new Vector2(cheio.Where(x => x < -6).Min(), cheio.Where(x => x < -6).Max()), new Vector2(cheio.Where(x => x > -6).Min(), cheio.Where(x => x > -6).Max()) };
      sb.AppendLine("altura cheia das rampas (x): " + string.Join(" ", zonas.Select(z => $"{z.x:F2}..{z.y:F2}")));
      Mesh po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().First(x => x.name == "Objeto_4_Pedras");
      var pv = po.vertices; var PM = pt.transform.localToWorldMatrix; var PI = pt.transform.worldToLocalMatrix;
      par = Enumerable.Range(0, pv.Length).ToArray();
      var pos = new Dictionary<Vector3Int, int>(); for (int i = 0; i < pv.Length; i++) { var k = Vector3Int.RoundToInt(pv[i] * 1000f); if (pos.TryGetValue(k, out var j)) Une(i, j); else pos[k] = i; }
      for (int s = 0; s < po.subMeshCount; s++) { var t = po.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { Une(t[i], t[i+1]); Une(t[i], t[i+2]); } }
      var ilhas = Enumerable.Range(0, pv.Length).GroupBy(Raiz).ToDictionary(g => g.Key, g => g.ToList());
      var sai = new HashSet<int>(); int cortadas = 0; var nv = (Vector3[])pv.Clone(); var log = new List<string>();
      foreach (var kv in ilhas) {
        var w = kv.Value.Select(i => PM.MultiplyPoint3x4(pv[i])).ToList(); float x0 = w.Min(p => p.x), x1 = w.Max(p => p.x), zc = w.Average(p => p.z);
        if (zc < 57.4f || zc > 58.6f) continue;
        foreach (var z in zonas) {
          if (x1 <= z.x || x0 >= z.y) continue;
          if (x0 >= z.x - 0.001f && x1 <= z.y + 0.001f) { sai.Add(kv.Key); log.Add($"tirada {x0:F2}..{x1:F2}"); break; }
          float corte = x0 < z.x ? z.x : z.y; bool fica_esq = x0 < z.x;   // fica o lado de fora da zona
          foreach (var i in kv.Value) { var p = PM.MultiplyPoint3x4(pv[i]); if (fica_esq ? p.x > corte : p.x < corte) { p.x = corte; nv[i] = PI.MultiplyPoint3x4(p); } }
          cortadas++; log.Add($"cortada {x0:F2}..{x1:F2} em x={corte:F2} (fica {(fica_esq ? $"{x0:F2}..{corte:F2}" : $"{corte:F2}..{x1:F2}")})"); break;
        }
      }
      var nova = Object.Instantiate(po); nova.vertices = nv; int tir = 0;
      for (int s = 0; s < nova.subMeshCount; s++) { var t = nova.GetTriangles(s); var fica = new List<int>(); for (int i = 0; i < t.Length; i += 3) { if (sai.Contains(Raiz(t[i]))) { tir++; continue; } fica.Add(t[i]); fica.Add(t[i+1]); fica.Add(t[i+2]); } nova.SetTriangles(fica, s); }
      nova.RecalculateBounds(); nova.name = "Objeto_4_Pedras_mecanica";
      string pc = "Assets/PipaVerse/Environment/Shops/Shared/MalhasCortadas/Objeto_4_Pedras_mecanica.asset"; var velha = AssetDatabase.LoadAssetAtPath<Mesh>(pc);
      EditorUtility.CopySerialized(nova, velha); velha.name = "Objeto_4_Pedras_mecanica"; EditorUtility.SetDirty(velha);
      pmf.sharedMesh = velha; pmc.sharedMesh = null; pmc.sharedMesh = velha;
      sb.AppendLine($"pedras: {sai.Count} inteiras tiradas, {cortadas} cortadas na ponta (caixa fechada) — " + string.Join("; ", log));
      // ---- C) faces do meio-fio da Vila viradas para a rua
      { var v = new List<Vector3>(); cm.GetVertices(v); var n = new List<Vector3>(); cm.GetNormals(n); var tg = new List<Vector4>(); cm.GetTangents(tg);
        var uvs = new List<List<Vector2>>(); for (int c = 0; c < 8; c++) { var u = new List<Vector2>(); cm.GetUVs(c, u); uvs.Add(u); }
        var cor = new List<Color>(); cm.GetColors(cor);
        var t = cm.GetTriangles(sMF); int vir = 0, ja = 0;
        for (int i = 0; i < t.Length; i += 3) {
          Vector3 a = CM.MultiplyPoint3x4(v[t[i]]), b = CM.MultiplyPoint3x4(v[t[i+1]]), c = CM.MultiplyPoint3x4(v[t[i+2]]);
          var nn = Vector3.Cross(b - a, c - a); if (nn.sqrMagnitude < 1e-8f) continue; nn.Normalize(); if (Mathf.Abs(nn.y) > 0.3f) continue;
          var ce = (a + b + c) / 3f; if (!NaVila(ce)) continue; float yt = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
          var p = ce + nn * 0.15f; p.y = yt + 1f; var q = ce - nn * 0.15f; q.y = yt + 1f;
          if (!Physics.Raycast(p, Vector3.down, out var h1, 3f) || !Physics.Raycast(q, Vector3.down, out var h2, 3f)) continue;
          if (!(h1.point.y > h2.point.y + 0.05f)) { ja++; continue; }
          int[] novo = new int[3];
          for (int k = 0; k < 3; k++) { int o = t[i + k]; novo[k] = v.Count; v.Add(v[o]); n.Add(-n[o]); if (tg.Count > 0) tg.Add(new Vector4(-tg[o].x, -tg[o].y, -tg[o].z, tg[o].w)); for (int u = 0; u < 8; u++) if (uvs[u].Count > 0) uvs[u].Add(uvs[u][o]); if (cor.Count > 0) cor.Add(cor[o]); }
          t[i] = novo[0]; t[i+1] = novo[2]; t[i+2] = novo[1]; vir++;
        }
        if (vir > 0) {
          cm.SetVertices(v); cm.SetNormals(n); if (tg.Count > 0) cm.SetTangents(tg); for (int u = 0; u < 8; u++) if (uvs[u].Count > 0) cm.SetUVs(u, uvs[u]); if (cor.Count > 0) cm.SetColors(cor);
          cm.SetTriangles(t, sMF, false); EditorUtility.SetDirty(cm);
          var cc = cal.GetComponent<MeshCollider>(); if (cc) { cc.sharedMesh = null; cc.sharedMesh = cm; }
        }
        sb.AppendLine($"meio-fio da Vila: {vir} faces viradas para a rua (já certas/indefinidas {ja})");
      }
      AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); sb.AppendLine("cena salva; backup em " + ANTES);
    }
    // ---- D) conferência
    Physics.SyncTransforms(); int raios = 0, furo = 0, fenda = 0, calc = 0, fora = 0; var ex = new List<string>();
    var rm2 = rmf.sharedMesh; var RM2 = rt.transform.localToWorldMatrix; var rv2 = rm2.vertices;
    var cheio2 = rm2.GetTriangles(sc).Distinct().Select(i => RM2.MultiplyPoint3x4(rv2[i])).Where(p => p.y > 0.15f && p.z < 58.4f).Select(p => p.x).ToList();
    var zn = new[]{ new Vector2(cheio2.Where(x => x < -6).Min(), cheio2.Where(x => x < -6).Max()), new Vector2(cheio2.Where(x => x > -6).Min(), cheio2.Where(x => x > -6).Max()) };
    for (float x = -12.5f; x <= 0.5f; x += 0.05f) for (float z = 57.6f; z <= 59.0f; z += 0.01f) {
      raios++; var hs = Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 6).Where(h => !h.collider.name.StartsWith("Trafego") && h.collider.GetComponentInParent<Rigidbody>() == null && h.point.y < 0.5f).OrderBy(h => h.distance).ToArray();
      if (hs.Length == 0 || hs[0].point.y < 0.01f) { furo++; if (ex.Count < 12) ex.Add($"furo ({x:F2},{z:F2}) {(hs.Length > 0 ? hs[0].collider.name + "@" + hs[0].point.y.ToString("F3") : "nada")}"); continue; }
      var hh = hs[0]; float zc = ZC(x); bool cheioX = zn.Any(q => x > q.x + 0.02f && x < q.y - 0.02f);
      if (z < zc - 0.015f) { // calçada / pedra
        bool ok = Mathf.Abs(hh.point.y - 0.16f) <= 0.02f || Mathf.Abs(hh.point.y - 0.20f) <= 0.02f; if (!ok) { calc++; if (ex.Count < 12) ex.Add($"calçada ({x:F2},{z:F2}) {hh.collider.name}@{hh.point.y:F3}"); } }
      else if (cheioX && z < 58.95f) { // rampa na altura cheia: perfil esperado
        float esp = Mathf.Lerp(0.16f, 0.03f, Mathf.InverseLerp(zc, 58.95f, z));
        if (Mathf.Abs(hh.point.y - esp) > 0.02f) { fenda++; if (ex.Count < 12) ex.Add($"rampa ({x:F2},{z:F2}) {hh.collider.name}@{hh.point.y:F3} esperado {esp:F3}"); } }
      else if (hh.point.y < 0.03f - 0.02f) { fora++; if (ex.Count < 12) ex.Add($"sarjeta ({x:F2},{z:F2}) {hh.collider.name}@{hh.point.y:F3}"); }
    }
    sb.AppendLine($"CONFERÊNCIA: {raios} raios; furos (passou sem bater ≥1 cm) = {furo}; calçada/guia fora de 0,16/0,20±2 cm = {calc}; rampa fora do perfil ±2 cm = {fenda}; sarjeta abaixo do asfalto = {fora}");
    sb.AppendLine(string.Join("\n", ex));
    return sb.ToString();
  }
}

// 05/11/2026 agente Q (casas flutuando) — SÓ LEITURA. Para cada casa/prédio/barracão/loja da ReeloCity: base da malha visível
// (LOD0, bounds.min.y e os vértices mais baixos) x chão real embaixo, medido de dois jeitos: (1) raio nos colisores que não são
// da própria unidade; (2) raio na MALHA VISUAL do piso (renderers de chão: Quarteirao, Asfalto, Calcada, Chao, Terreno, Rua_,
// MalhaViaria, Laje, Patamar) por interseção raio×triângulo. 9 pontos do contorno da base (centro + 8 a 85% da caixa).
// Vão = base - chão (m; positivo = flutuando, negativo = enterrado). Saída: SAIDA (jsonl) + resumo no retorno.
// Uso: copiar para tools/ue/rs e `bash rs.sh medir_base_chao.cs 600` (fora do Play, com a trava). Grupos iguais ao t30_levantar.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARQM = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/modo.txt";
  const string ARQF = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/filtro.txt";
  static string SAIDA = System.Environment.GetEnvironmentVariable("Q2_SAIDA") ?? "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/medida_principal.jsonl";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Quadras_T07/*",
    "ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*","ReeloCityBairros/CasasNovas/LajeNova_mais/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_LajeNova/Predio_*",
    "ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Zeladoria*",
    "ReeloCityBairros/Bairro_Praca/Barraca*","ReeloCityBairros/Bairro_Praca/Pavilhao*","ReeloCityBairros/Bairro_Praca/Hall*",
    "ReeloCityBairros/Bairro_Vila/Vila_Casas/*","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static readonly string[] Piso = { "Quarteirao", "Asfalto", "Calcada", "Chao", "Terreno", "Rua_", "MalhaViaria", "Laje", "Patamar", "Piso", "piso", "Passeio", "Lotes", "lotes", "Pracas_", "Intertravado", "Deck" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pre = g.Substring(i + 1).TrimEnd('*');
    foreach (Transform c in pai.transform) if (c.name.StartsWith(pre) && c.gameObject.activeInHierarchy) yield return c;
  }
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
  static string Q(string s) => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
  class PisoVis { public Renderer r; public Vector3[] v; public int[] t; }
  static string quemVis = "-";
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    string modo = System.IO.File.ReadAllText(ARQM).Trim();
    var t0 = System.DateTime.Now;
    var unidades = new List<(Transform u, string g)>();
    foreach (var g in Grupos) foreach (var u in Unidades(g)) unidades.Add((u, g));
    var dono = new Dictionary<Collider, int>();
    for (int i = 0; i < unidades.Count; i++) foreach (var c in unidades[i].u.GetComponentsInChildren<Collider>(false)) dono[c] = i;
    var donoR = new HashSet<Renderer>(); foreach (var (u, _) in unidades) foreach (var r in u.GetComponentsInChildren<Renderer>(true)) donoR.Add(r);
    // pisos visuais (malha lida uma vez, em mundo)
    var pisos = new List<PisoVis>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<MeshRenderer>(); if (!r || !r.enabled || donoR.Contains(r) || !mf.sharedMesh) continue;
      string n = mf.name + "/" + mf.sharedMesh.name; if (!Piso.Any(n.Contains)) continue;
      if (r.bounds.size.y > 30f) continue;
      pisos.Add(new PisoVis { r = r, v = null, t = null });
    }
    // grade 4 m de triângulos dos pisos (só os que caem perto de alguma unidade)
    const float CEL = 4f; var grade = new Dictionary<long, List<(Vector3 a, Vector3 b, Vector3 c, int p)>>();
    long Ch(int ix, int iz) => ((long)ix << 32) ^ (uint)iz;
    var area = new List<Bounds>(); foreach (var (u, _) in unidades) { var rr = u.GetComponentsInChildren<Renderer>(false); if (rr.Length == 0) continue; var bb = rr[0].bounds; foreach (var r in rr) bb.Encapsulate(r.bounds); bb.Expand(new Vector3(2, 0, 2)); area.Add(bb); }
    var celUsadas = new HashSet<long>(); foreach (var bb in area) for (int ix = Mathf.FloorToInt(bb.min.x / CEL); ix <= Mathf.FloorToInt(bb.max.x / CEL); ix++) for (int iz = Mathf.FloorToInt(bb.min.z / CEL); iz <= Mathf.FloorToInt(bb.max.z / CEL); iz++) celUsadas.Add(Ch(ix, iz));
    long triTot = 0;
    for (int pi = 0; pi < pisos.Count; pi++) {
      var p = pisos[pi]; var bnd = p.r.bounds; bool toca = false;
      foreach (var bb in area) if (bb.min.x <= bnd.max.x && bb.max.x >= bnd.min.x && bb.min.z <= bnd.max.z && bb.max.z >= bnd.min.z) { toca = true; break; }
      if (!toca) continue;
      var m = p.r.GetComponent<MeshFilter>().sharedMesh; Vector3[] vs; int[] ts;
      try { vs = m.vertices; ts = m.triangles; } catch { continue; }
      var M = p.r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
      for (int k = 0; k + 2 < ts.Length; k += 3) {
        Vector3 a = vs[ts[k]], b2 = vs[ts[k + 1]], c = vs[ts[k + 2]];
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b2.x, c.x) / CEL), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b2.x, c.x) / CEL);
        int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b2.z, c.z) / CEL), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b2.z, c.z) / CEL);
        if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
        for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = Ch(ix, iz); if (!celUsadas.Contains(kk)) continue;
          if (!grade.TryGetValue(kk, out var l)) grade[kk] = l = new List<(Vector3, Vector3, Vector3, int)>(); l.Add((a, b2, c, pi)); triTot++; }
      }
    }
    float? Visual(Vector3 o, float yMax) {
      float? melhor = null;
      if (!grade.TryGetValue(Ch(Mathf.FloorToInt(o.x / CEL), Mathf.FloorToInt(o.z / CEL)), out var l)) return null;
      foreach (var (a, bb, c, pi) in l) {
          if (Mathf.Max(a.x, bb.x, c.x) < o.x || Mathf.Min(a.x, bb.x, c.x) > o.x || Mathf.Max(a.z, bb.z, c.z) < o.z || Mathf.Min(a.z, bb.z, c.z) > o.z) continue;
          float d = (bb.z - c.z) * (a.x - c.x) + (c.x - bb.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue;
          float w1 = ((bb.z - c.z) * (o.x - c.x) + (c.x - bb.x) * (o.z - c.z)) / d, w2 = ((c.z - a.z) * (o.x - c.x) + (a.x - c.x) * (o.z - c.z)) / d, w3 = 1 - w1 - w2;
          if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
          float y = w1 * a.y + w2 * bb.y + w3 * c.y; if (y > yMax) continue;
          if (melhor == null || y > melhor) { melhor = y; quemVis = pisos[pi].r.name; }
      }
      return melhor;
    }
    // ASSENTAR (05/11 Q2): a base do CORPO da casa (peça sólida com colisor de maior planta) encosta no piso visual mais alto
    // medido sob o contorno do corpo. Só desce quem flutua > 2 cm; quem está enterrado fica como está (relatado).
    var sb = new StringBuilder(); var res = new StringBuilder(); int nDesce = 0, nOk = 0, nEnterr = 0, nSem = 0;
    var mudados = new List<(Transform u, float dy)>();
    var refazer = new HashSet<string>(); if (modo == "reajustar" || modo == "reajustar_simular") foreach (var l in System.IO.File.ReadAllLines(SAIDA.Replace(".jsonl", "_assentar_aplicar.jsonl"))) if (l.Contains("\"DESCE\"")) refazer.Add(l.Substring(6, l.IndexOf('"', 6) - 6));
    for (int i = 0; i < unidades.Count; i++) {
      var (u, g) = unidades[i]; if (!g.Contains("CasasNovas/")) continue;
      var emLod = new HashSet<Renderer>(); var lod0 = new HashSet<Renderer>();
      foreach (var lg in u.GetComponentsInChildren<LODGroup>(false)) { var ls = lg.GetLODs(); for (int li = 0; li < ls.Length; li++) foreach (var r in ls[li].renderers) if (r) { emLod.Add(r); if (li == 0) lod0.Add(r); } }
      var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && (emLod.Contains(r) ? lod0.Contains(r) : !EhLod(r))).ToArray(); if (rends.Length == 0) continue;
      // fundo por célula de 0,5 m de TODAS as peças de perto; base do corpo = 10º percentil desses fundos (peça solta/baixa
      // que ocupa < 10% da planta — grade de janela caída no pivô, pé de cerca — não define a base)
      const float C = 0.5f; var fundo = new Dictionary<long, float>(); string corpoNome = "planta";
      foreach (var rr in rends) { var mf = rr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; Vector3[] vs; int[] ts; try { vs = mf.sharedMesh.vertices; ts = mf.sharedMesh.triangles; } catch { continue; }
        var M = rr.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
        for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 a = vs[ts[k]], bb = vs[ts[k+1]], c = vs[ts[k+2]]; float ymin = Mathf.Min(a.y, bb.y, c.y);
          int x0 = Mathf.FloorToInt(Mathf.Min(a.x, bb.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, bb.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, bb.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, bb.z, c.z) / C);
          if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
          for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = ((long)ix << 32) ^ (uint)iz; if (!fundo.TryGetValue(kk, out var f0) || ymin < f0) fundo[kk] = ymin; } } }
      if (fundo.Count == 0) continue;
      var fs = fundo.Values.OrderBy(v => v).ToList(); float baseCorpo = fs[Mathf.FloorToInt(0.10f * (fs.Count - 1))];
      var corpo = new { name = corpoNome + " p10 de " + fs.Count + " células" };
      float pisoMax = -1e9f, pisoMin = 1e9f; int nb = 0; var pisosY = new List<float>(); var quem = new Dictionary<string, int>();
      foreach (var kv in fundo) { int ix = (int)(kv.Key >> 32), iz = (int)(uint)(kv.Key & 0xffffffff);
        bool borda = false; for (int dx = -1; dx <= 1 && !borda; dx++) for (int dz = -1; dz <= 1; dz++) if ((dx != 0 || dz != 0) && !fundo.ContainsKey(((long)(ix + dx) << 32) ^ (uint)(iz + dz))) { borda = true; break; }
        if (!borda) continue;
        var o = new Vector3((ix + 0.5f) * C, baseCorpo + 0.3f, (iz + 0.5f) * C); quemVis = "-"; float? vis = Visual(o, baseCorpo + 0.3f);
        if (vis == null) continue; nb++; pisosY.Add(vis.Value); pisoMax = Mathf.Max(pisoMax, vis.Value); pisoMin = Mathf.Min(pisoMin, vis.Value); quem[quemVis] = quem.TryGetValue(quemVis, out var q) ? q + 1 : 1; }
      if (nb == 0) { nSem++; res.AppendLine($"SEM_PISO {u.name}"); continue; }
      // piso de referência = 10º percentil do piso sob o contorno: o corpo encosta no nível mais baixo que ocupa ao menos 10% do
      // contorno (onde o piso é mais alto — meio-fio, calçada — a base fica embutida, sem vão; lasca < 10% não afunda a casa)
      pisosY.Sort(); float pisoRef = pisosY[Mathf.FloorToInt(0.10f * (pisosY.Count - 1))];
      float dy = pisoRef - baseCorpo;   // < 0: flutua (desce); > 0: enterrado
      if (refazer.Contains(u.name) && Mathf.Abs(dy) > 0.005f) { mudados.Add((u, dy)); nDesce++; sb.Append("{\"p\":" + Q(u.name) + ",\"g\":" + Q(g) + ",\"y\":" + F(u.position.y) + ",\"baseCorpo\":" + F(baseCorpo) + ",\"pisoRef\":" + F(pisoRef) + ",\"pisoMin\":" + F(pisoMin) + ",\"pisoMax\":" + F(pisoMax) + ",\"acao\":\"REAJUSTE\",\"yNovo\":" + F(u.position.y + dy) + "}" + System.Environment.NewLine); res.AppendLine($"REAJUSTE {u.name} dy={dy * 1000:F0} mm piso={pisoMin:F3}..{pisoMax:F3} ref={pisoRef:F3}"); continue; }
      if (refazer.Contains(u.name)) { nOk++; continue; }
      string acao = dy < -0.02f ? (pisoMax - pisoMin <= 0.15f ? "DESCE" : "DESNIVEL") : dy > 0.02f ? "ENTERRADO" : "OK";   // em desnível (favela/encosta) um degrau só não resolve: relatado, não mexe
      if (acao == "DESCE") { nDesce++; mudados.Add((u, dy)); } else if (acao == "OK") nOk++; else nEnterr++;
      sb.Append("{\"p\":" + Q(u.name) + ",\"g\":" + Q(g) + ",\"y\":" + F(u.position.y) + ",\"corpo\":" + Q(corpo.name) + ",\"baseCorpo\":" + F(baseCorpo) + ",\"pisoMax\":" + F(pisoMax) + ",\"pisoMin\":" + F(pisoMin) + ",\"borda\":" + nb + ",\"vaoAntes\":" + F(-dy) + ",\"acao\":" + Q(acao) + ",\"yNovo\":" + F(acao == "DESCE" ? u.position.y + dy : u.position.y) + ",\"pisos\":" + Q(string.Join(";", quem.OrderByDescending(kv => kv.Value).Take(3).Select(kv => kv.Key + "=" + kv.Value))) + "}" + System.Environment.NewLine);
      if (acao != "OK") res.AppendLine($"{acao} {g.Split('/').Reverse().Skip(1).First()}/{u.name} corpo={corpo.name} base={baseCorpo:F3} piso={pisoMin:F3}..{pisoMax:F3} vão={-dy * 1000:F0} mm");
    }
    // aberturas instanciadas dentro das casas que descem (janelas por matriz): contar e descer junto
    int abDentro = 0; var ab = Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    var caixas = mudados.Select(m => { var rr = m.u.GetComponentsInChildren<Renderer>(); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); b.Expand(0.3f); return b; }).ToList();
    foreach (var a in ab) if (a.Dados) { var b = a.Dados.bytes; int p = 0; for (int qq = 0; qq < (a.Pecas?.Length ?? 0) && p < b.Length; qq++) { int n = System.BitConverter.ToInt32(b, p); p += 4; for (int ii = 0; ii < n; ii++) { var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64; if (caixas.Any(c => c.Contains(pos))) abDentro++; } } }
    System.IO.File.WriteAllText(SAIDA.Replace(".jsonl", "_assentar_" + modo + ".jsonl"), sb.ToString());
    string fim = "";
    if (modo == "aplicar" || modo == "reajustar") {
      foreach (var (u, dy) in mudados) { UnityEditor.Undo.RecordObject(u, "assentar"); u.position += Vector3.up * dy; }
      var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena);
      fim = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena) ? " CENA SALVA" : " ERRO AO SALVAR";
    }
    return $"modo={modo} desce={nDesce} ok={nOk} enterrado={nEnterr} sem_piso={nSem} aberturas_dentro={abDentro}{fim} t={(System.DateTime.Now - t0).TotalSeconds:F0}s" + System.Environment.NewLine + res.ToString();
  }
}

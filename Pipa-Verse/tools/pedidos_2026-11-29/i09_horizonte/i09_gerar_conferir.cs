// i09 (29/11/2026) — GERADOR do horizonte de silhuetas (prédios distantes bem leves). Ver PROVA.txt nesta pasta.
// Lê (SEM gravar) a cena fonte Assets/PipaVerse/Cenas/ReeloCity.unity e grava SÓ dois assets novos:
//   Assets/PipaVerse/Resources/Horizonte/HorizonteSilhuetas.asset  (Mesh: um prisma de 8 vértices / 10 triângulos por prédio/casa)
//   Assets/PipaVerse/Resources/Horizonte/HorizonteSilhueta.mat     (material do shader PipaVerse/HorizonteSilhueta)
// e o relatório tools/pedidos_2026-11-29/i09_horizonte/gerar_relatorio.txt (contagens, triângulos, memória).
// Rodar FORA do Play, com o editor aberto, DEPOIS do "python aplicar.py --aplicar" (o shader precisa estar importado):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i09_horizonte/i09_gerar_conferir.cs" 900   (só conta, não grava)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i09_horizonte/i09_gerar.cs" 900            (grava os 2 assets)
// O rs.sh não passa argumento: o modo é a constante MODO (i09_gerar_conferir.cs é cópia com MODO = "conferir", feita pelo compilar.py).
// Gravar exige tools/.trava_unity/dono.txt com "i09". A ReeloCity NÃO é salva: se não estiver aberta, abre aditiva e fecha sem salvar.
// Regerar quando a cidade mudar muito (prédios novos/apagados): é só rodar de novo (sobrescreve os 2 assets). NÃO exige regerar setores.
//
// O QUE VIRA SILHUETA: renderizadores ativos sob ReeloCityBairros e ModelosCenario (Interiores não), sem nome de árvore/poste/fio/
// chão/água/veículo etc. (EXCLUI), agrupados pelo "prédio": o ancestral mais alto cuja caixa de todos os renderizadores dele tem
// até GRUPO_MAX (35) m de lado (uma casa feita de 20 peças vira 1 prisma). Prisma = caixa orientada pelo giro (Y) da raiz do grupo, do
// pé até o topo. Fica só se: altura >= ALTURA_MIN, lado menor >= LADO_MIN, e as peças cobrem >= OCUPACAO da planta (uma pasta de
// postes/bancos não vira "prédio"). Prisma dentro de outro maior (planta e altura) sai. Tudo determinístico (ordem pelo caminho).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
public static class Script {
  const string MODO = "conferir";
  const string TAREFA = "i09";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string REL = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i09_horizonte/gerar_relatorio.txt";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string PASTA = "Assets/PipaVerse/Resources/Horizonte";
  const string MALHA = PASTA + "/HorizonteSilhuetas.asset", MAT = PASTA + "/HorizonteSilhueta.mat";
  const string SHADER = "Assets/PipaVerse/Shaders/HorizonteSilhueta.shader";
  static readonly string[] RAIZES = { "ReeloCityBairros", "ModelosCenario" };
  /// <summary>Lado máximo (m) da caixa de um grupo (prédio). Acima disso o grupo desce para os filhos.</summary>
  const float GRUPO_MAX = 35f;
  /// <summary>Renderizador sozinho maior que isto (m, lado) não entra (chão/terreno/malha de bairro).</summary>
  const float GRANDE = 200f;
  const float ALTURA_MIN = 4.5f, LADO_MIN = 2.5f, OCUPACAO = 0.30f;
  /// <summary>Teto de prismas (os maiores por volume ficam). 30 000 × 10 triângulos = 300 mil no pior caso.</summary>
  const int MAX_PRISMAS = 30000;
  /// <summary>Pedaço do caminho (minúsculo, contém) que tira o renderizador do horizonte.</summary>
  static readonly string[] EXCLUI = {
    "arvore", "árvore", "palmeira", "coqueiro", "tree", "palm", "arbusto", "planta", "folha", "capim", "bambu", "grama", "flor",
    "poste", "fio", "fiacao", "fiação", "cabo", "ramal", "luzled", "lamp", "lampada", "lâmpada", "isolador", "transformador", "antena", "refletor",
    "cerca", "grade", "placa", "outdoor", "banner", "bandeira", "pipa", "linha", "toldo", "barraca", "banco", "lixeira", "cone", "hidrante", "orelhao",
    "chao", "chão", "terreno", "morro", "encosta", "talude", "patamar", "rua", "calcad", "calçad", "asfalto", "piso", "passeio", "meio_fio", "meiofio",
    "agua", "água", "dagua", "lago", "riacho", "rio_", "praia", "areia", "pedra", "rocha", "seixo",
    "carro", "onibus", "ônibus", "moto", "bike", "bmx", "skate", "veiculo", "veículo", "caminhao", "caminhão",
    "colis", "collider", "trigger", "vaso", "floreira", "canteiro", "trave", "rede", "cesta", "grind", "rampa", "corrimao", "corrimão" };

  class Peca { public Renderer r; public Bounds b; public Vector3[] cantos; }
  class Prisma { public Vector3 centro; public Vector2[] planta; public float y0, y1, area, volume; public string nome; }

  public static string Run() {
    var sb = new StringBuilder();
    void L(string s) { sb.AppendLine(s); }
    L($"i09 gerar ({MODO}) {System.DateTime.Now:dd/MM/yyyy HH:mm:ss}");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return Fim(sb, "RECUSADO: o editor está em Play");
    bool gravar = MODO == "aplicar";
    if (gravar) {
      string dono = File.Exists(TRAVA) ? File.ReadAllText(TRAVA) : null;
      if (dono == null || !dono.ToLowerInvariant().Contains(TAREFA)) return Fim(sb, $"RECUSADO: sem a trava do Unity em nome de {TAREFA} ({TRAVA}: {(dono == null ? "não existe" : dono.Trim())}). Nada gravado.");
      if (AssetDatabase.LoadAssetAtPath<Shader>(SHADER) == null) return Fim(sb, $"RECUSADO: {SHADER} não existe/importado — rode antes 'python aplicar.py --aplicar' e abra o editor. Nada gravado.");
    }
    // a cena fonte: aberta (usa como está, sem salvar) ou aditiva só para ler
    var cena = SceneManager.GetSceneByPath(FONTE); bool abri = false;
    if (!cena.IsValid() || !cena.isLoaded) { cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Additive); abri = true; }
    try {
      var pecas = new List<Peca>(); int excluidos = 0, grandes = 0, total = 0;
      foreach (var raiz in cena.GetRootGameObjects().Where(g => RAIZES.Contains(g.name)).OrderBy(g => g.name))
        foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(false)) {
          total++;
          if (!r.enabled) continue;
          var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
          string cam = Caminho(r.transform).ToLowerInvariant();
          if (EXCLUI.Any(x => cam.Contains(x))) { excluidos++; continue; }
          var b = r.bounds;
          if (Mathf.Max(b.size.x, b.size.z) > GRANDE) { grandes++; continue; }
          pecas.Add(new Peca { r = r, b = b, cantos = Cantos(r) });
        }
      L($"renderizadores sob {string.Join("+", RAIZES)}: {total}; fora pelo nome: {excluidos}; maiores que {GRANDE} m: {grandes}; peças: {pecas.Count}");
      // caixa de cada ancestral (todas as peças abaixo dele)
      var caixa = new Dictionary<Transform, Bounds>();
      foreach (var p in pecas)
        for (var t = p.r.transform; t != null; t = t.parent) {
          if (caixa.TryGetValue(t, out var bb)) { bb.Encapsulate(p.b); caixa[t] = bb; } else caixa[t] = p.b;
        }
      // grupo = ancestral mais alto (abaixo das raízes) com caixa até GRUPO_MAX de lado
      var grupos = new Dictionary<Transform, List<Peca>>();
      foreach (var p in pecas) {
        Transform g = p.r.transform;
        for (var t = p.r.transform.parent; t != null && t.parent != null; t = t.parent) {   // t.parent != null: a raiz (ReeloCityBairros) nunca é grupo
          var bb = caixa[t]; if (Mathf.Max(bb.size.x, bb.size.z) > GRUPO_MAX) break;
          g = t;
        }
        if (!grupos.TryGetValue(g, out var l)) grupos[g] = l = new List<Peca>();
        l.Add(p);
      }
      var prismas = new List<Prisma>(); int baixos = 0, finos = 0, vazios = 0;
      foreach (var kv in grupos.OrderBy(k => Caminho(k.Key), System.StringComparer.Ordinal)) {
        float giro = kv.Key.eulerAngles.y;
        var q = Quaternion.Euler(0f, -giro, 0f);
        float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue, somaArea = 0f;
        foreach (var p in kv.Value) {
          float a0 = float.MaxValue, a1 = float.MinValue, c0 = float.MaxValue, c1 = float.MinValue;
          foreach (var c in p.cantos) {
            var l = q * c;
            a0 = Mathf.Min(a0, l.x); a1 = Mathf.Max(a1, l.x); c0 = Mathf.Min(c0, l.z); c1 = Mathf.Max(c1, l.z);
            y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
          }
          x0 = Mathf.Min(x0, a0); x1 = Mathf.Max(x1, a1); z0 = Mathf.Min(z0, c0); z1 = Mathf.Max(z1, c1);
          somaArea += (a1 - a0) * (c1 - c0);
        }
        float lx = x1 - x0, lz = z1 - z0, h = y1 - y0, area = lx * lz;
        if (h < ALTURA_MIN) { baixos++; continue; }
        if (Mathf.Min(lx, lz) < LADO_MIN) { finos++; continue; }
        if (somaArea < OCUPACAO * area) { vazios++; continue; }
        var qi = Quaternion.Euler(0f, giro, 0f);
        var planta = new Vector2[4];
        var loc = new[] { new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), new Vector3(x1, 0, z0) };   // horário visto de cima
        for (int i = 0; i < 4; i++) { var w = qi * loc[i]; planta[i] = new Vector2(w.x, w.z); }
        var cen = qi * new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f);
        prismas.Add(new Prisma { centro = new Vector3(cen.x, (y0 + y1) * 0.5f, cen.z), planta = planta, y0 = y0, y1 = y1, area = area, volume = area * h, nome = Caminho(kv.Key) });
      }
      L($"grupos (prédios/casas): {grupos.Count}; fora: baixos (< {ALTURA_MIN} m) {baixos}, finos (< {LADO_MIN} m) {finos}, vazios (peças < {OCUPACAO:P0} da planta) {vazios}");
      // prisma contido em outro (planta dentro e altura dentro) sai — grade de 50 m para achar vizinhos
      var grade = new Dictionary<Vector2Int, List<int>>();
      for (int i = 0; i < prismas.Count; i++) { var k = Chave(prismas[i].centro); if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>(); l.Add(i); }
      var fora = new bool[prismas.Count]; int contidos = 0;
      var ordem = Enumerable.Range(0, prismas.Count).OrderByDescending(i => prismas[i].volume).ThenBy(i => prismas[i].nome, System.StringComparer.Ordinal).ToList();
      foreach (int i in ordem) {
        if (fora[i]) continue; var a = prismas[i]; var k = Chave(a.centro);
        for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) {
          if (!grade.TryGetValue(new Vector2Int(k.x + dx, k.y + dz), out var l)) continue;
          foreach (int j in l) {
            if (j == i || fora[j]) continue; var b = prismas[j];
            if (b.volume > a.volume || b.y0 < a.y0 - 0.5f || b.y1 > a.y1 + 0.5f) continue;
            if (b.planta.All(p => Dentro(a.planta, p, 0.5f))) { fora[j] = true; contidos++; }
          }
        }
      }
      var finais = ordem.Where(i => !fora[i]).Take(MAX_PRISMAS).OrderBy(i => prismas[i].nome, System.StringComparer.Ordinal).ThenBy(i => i).Select(i => prismas[i]).ToList();
      int cortados = Mathf.Max(0, ordem.Count(i => !fora[i]) - MAX_PRISMAS);
      L($"prismas: {prismas.Count}; dentro de outro maior: {contidos}; além do teto de {MAX_PRISMAS}: {cortados}; FINAIS: {finais.Count}");
      if (finais.Count > 0) {
        float hMax = finais.Max(p => p.y1 - p.y0), hMed = finais.Average(p => p.y1 - p.y0);
        L($"altura dos prismas: média {hMed:F1} m, maior {hMax:F1} m; acima de 15 m: {finais.Count(p => p.y1 - p.y0 > 15f)}");
      }
      // malha
      int nv = finais.Count * 8, nt = finais.Count * 10;
      var vs = new Vector3[nv]; var uv = new Vector4[nv]; var tri = new int[nt * 3];
      var mn = Vector3.one * float.MaxValue; var mx = Vector3.one * float.MinValue;
      for (int i = 0; i < finais.Count; i++) {
        var p = finais[i]; int v0 = i * 8, t0 = i * 30;
        float baixo = p.y0 - 1f;   // 1 m abaixo do pé: sem fresta no horizonte
        for (int k = 0; k < 4; k++) {
          vs[v0 + k] = new Vector3(p.planta[k].x, baixo, p.planta[k].y);
          vs[v0 + 4 + k] = new Vector3(p.planta[k].x, p.y1, p.planta[k].y);
        }
        for (int k = 0; k < 8; k++) { uv[v0 + k] = new Vector4(p.centro.x, p.centro.y, p.centro.z, 0f); mn = Vector3.Min(mn, vs[v0 + k]); mx = Vector3.Max(mx, vs[v0 + k]); }
        // planta 0..3 em sentido horário visto de cima (Unity: frente = horário) -> topo 4,5,6 / 4,6,7
        int[] f = { 4, 5, 6, 4, 6, 7 };
        int n = 0; foreach (int x in f) tri[t0 + n++] = v0 + x;
        for (int k = 0; k < 4; k++) {   // paredes de fora: a, b = cantos k, k+1 (horário de cima) -> vista de fora, horário: a_baixo, b_cima, a_cima / a_baixo, b_baixo, b_cima
          int a = k, b = (k + 1) % 4;
          int[] w = { a, 4 + b, 4 + a, a, b, 4 + b };
          foreach (int x in w) tri[t0 + n++] = v0 + x;
        }
      }
      long bytes = (long)nv * (12 + 16) + (long)nt * 3 * (nv > 65535 ? 4 : 2);
      L($"malha: {nv} vértices (posição 12 B + centro 16 B), {nt} triângulos, índices {(nv > 65535 ? "32" : "16")} bits -> {bytes / 1048576f:F2} MB na GPU (1 desenho, sem textura); a malha NÃO fica legível na CPU");
      if (!gravar) return Fim(sb, "CONFERIR: nada gravado.");
      if (!AssetDatabase.IsValidFolder("Assets/PipaVerse/Resources")) return Fim(sb, "RECUSADO: Assets/PipaVerse/Resources não existe");
      if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources", "Horizonte");
      var malha = new Mesh { name = "HorizonteSilhuetas", indexFormat = nv > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
      malha.SetVertices(vs); malha.SetUVs(0, uv); malha.SetTriangles(tri, 0, false);
      // caixa enorme: a câmera está sempre dentro dela, nada corta a malha pela caixa (os vértices são puxados no shader)
      malha.bounds = new Bounds((mn + mx) * 0.5f, (mx - mn) + Vector3.one * 20000f);
      var velha = AssetDatabase.LoadAssetAtPath<Mesh>(MALHA);
      if (velha != null) { EditorUtility.CopySerialized(malha, velha); EditorUtility.SetDirty(velha); Object.DestroyImmediate(malha); }
      else AssetDatabase.CreateAsset(malha, MALHA);
      { var m2 = AssetDatabase.LoadAssetAtPath<Mesh>(MALHA); var so = new SerializedObject(m2); var pr = so.FindProperty("m_IsReadable"); if (pr != null) { pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); } EditorUtility.SetDirty(m2); }   // não legível: só a cópia da GPU fica na memória
      var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT);
      if (mat == null) { mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(SHADER)) { name = "HorizonteSilhueta" }; mat.enableInstancing = false; AssetDatabase.CreateAsset(mat, MAT); }
      AssetDatabase.SaveAssets();
      L($"GRAVADO: {MALHA} e {MAT}");
      return Fim(sb, "ok");
    } finally {
      if (abri) EditorSceneManager.CloseScene(cena, true);
    }
  }

  static string Fim(StringBuilder sb, string s) {
    sb.AppendLine(s);
    try { File.WriteAllText(REL, sb.ToString()); } catch (System.Exception e) { sb.AppendLine("relatório não gravado: " + e.Message); }
    Debug.Log("[i09] " + sb.ToString().Replace("\n", " | "));
    return sb.ToString();
  }

  static Vector2Int Chave(Vector3 p) => new Vector2Int(Mathf.FloorToInt(p.x / 50f), Mathf.FloorToInt(p.z / 50f));

  static string Caminho(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }

  /// <summary>8 cantos (mundo) da caixa local da malha do renderizador.</summary>
  static Vector3[] Cantos(Renderer r) {
    var lb = r.localBounds; var m = r.transform.localToWorldMatrix; var c = lb.center; var e = lb.extents; var o = new Vector3[8]; int i = 0;
    for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
      o[i++] = m.MultiplyPoint3x4(c + Vector3.Scale(e, new Vector3(x, y, z)));
    return o;
  }

  /// <summary>Ponto dentro do quadrilátero convexo (com folga em m).</summary>
  static bool Dentro(Vector2[] q, Vector2 p, float folga) {
    bool pos = false, neg = false;
    for (int i = 0; i < q.Length; i++) {
      var a = q[i]; var b = q[(i + 1) % q.Length]; var ab = b - a; float len = ab.magnitude; if (len < 1e-4f) continue;
      float d = (ab.x * (p.y - a.y) - ab.y * (p.x - a.x)) / len;   // distância com sinal à aresta
      if (d > folga) pos = true; if (d < -folga) neg = true;
    }
    return !(pos && neg);
  }
}

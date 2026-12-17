// hz_regerar (06/12/2026) — REGERA o horizonte de silhuetas (itens 7 e 8 do Eduardo: paredões azuis e face gigante colada na câmera).
// Derivado de tools/pedidos_2026-11-29/i09_horizonte/i09_gerar.cs. Lê (SEM gravar) a cena fonte Assets/PipaVerse/Cenas/ReeloCity.unity e grava:
//   Assets/PipaVerse/Resources/Horizonte/HorizonteSilhuetas.asset  (Mesh: prisma de 8 vértices / 10 triângulos; UV0 = centro xyz + RAIO da planta em w)
//   Assets/PipaVerse/Resources/Horizonte/HorizonteResumo.txt       ("excluidos=M", lido pelo HorizonteSilhuetas.cs para o log [Horizonte])
//   (o material HorizonteSilhueta.mat só é criado se não existir; o coordenador aplica o .mat novo do pacote)
// e o relatório tools/pedidos_2026-12-06/correcoes_2005/c_horizonte/regerar_relatorio.txt.
// MUDANÇAS em relação ao i09_gerar.cs:
//   1. EXCLUI_MONUMENTO: estátua/monumento/arquibancada/estádio/tribuna saem do horizonte pelo caminho (a Estatua_Digo 43x37x43 m e as caixas
//      90x142 m das arquibancadas deixam de existir).
//   2. Peça de nome cobertura/estrutura com mais de COBERTURA_MIN m de lado sai (teto/estrutura de estádio).
//   3. Peça grande (> VAZIA_LADO m) cujo volume de malha / volume da caixa < VAZIA_RAZAO sai (caixa muito maior que a malha real). Só vale se a malha é
//      legível; sem leitura a peça fica e o relatório conta "sem leitura".
//   4. Prisma com lado > QUEBRA_LADO é quebrado em caixas de até SEGMENTO m (cada uma com a mesma checagem de altura/lado/ocupação).
//   5. UV0.w = raio da planta (o shader nunca deixa o prisma colado na câmera cobrir a tela).
//   6. Linha de log de prova "[Horizonte] prismas=N excluidos=M".
// Rodar FORA do Play, editor aberto, DEPOIS do coordenador aplicar o shader novo (HorizonteSilhueta.shader) e o HorizonteSilhuetas.cs:
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/ue/rs/hz_regerar.cs" 900
// Modo: MODO = "conferir" só conta (não grava); "aplicar" grava (exige tools/.trava_unity/dono.txt com "hz", "i09" ou "horizonte").
// A ReeloCity NÃO é salva: se não estiver aberta, abre aditiva e fecha sem salvar.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
public static class Script {
  const string MODO = "conferir";   // "conferir" = só conta
  static readonly string[] TAREFAS = { "hz", "i09", "horizonte" };
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string REL = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-06/correcoes_2005/c_horizonte/regerar_relatorio.txt";
  const string RESUMO = "Assets/PipaVerse/Resources/Horizonte/HorizonteResumo.txt";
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
  /// <summary>Peça de nome cobertura/estrutura com mais de isto (m, lado) é teto/estrutura de estádio e sai.</summary>
  const float COBERTURA_MIN = 25f;
  /// <summary>Peça maior que VAZIA_LADO (m) com volume de malha / volume da caixa abaixo de VAZIA_RAZAO é caixa vazia e sai.</summary>
  const float VAZIA_LADO = 40f, VAZIA_RAZAO = 0.03f;
  /// <summary>Prisma com lado maior que QUEBRA_LADO (m) é quebrado em caixas de até SEGMENTO m.</summary>
  const float QUEBRA_LADO = 40f, SEGMENTO = 30f;
  /// <summary>Pedaço do caminho (minúsculo, contém) de estátua/monumento/estádio: nunca vira silhueta.</summary>
  static readonly string[] EXCLUI_MONUMENTO = { "estatua", "estátua", "monumento", "arquibancada", "estadio", "estádio", "tribuna" };
  static readonly string[] COBERTURA = { "cobertura", "estrutura" };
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
  struct Rc { public float a0, a1, c0, c1, y0, y1; }
  class Prisma { public Vector3 centro; public Vector2[] planta; public float y0, y1, area, volume, raio; public string nome; }

  public static string Run() {
    var sb = new StringBuilder();
    void L(string s) { sb.AppendLine(s); }
    L($"hz_regerar ({MODO}) {System.DateTime.Now:dd/MM/yyyy HH:mm:ss}");
    if (EditorApplication.isPlayingOrWillChangePlaymode) return Fim(sb, "RECUSADO: o editor está em Play");
    bool gravar = MODO == "aplicar";
    if (gravar) {
      string dono = File.Exists(TRAVA) ? File.ReadAllText(TRAVA) : null;
      if (dono == null || !TAREFAS.Any(x => dono.ToLowerInvariant().Contains(x))) return Fim(sb, $"RECUSADO: sem a trava do Unity em nome de {string.Join("/", TAREFAS)} ({TRAVA}: {(dono == null ? "não existe" : dono.Trim())}). Nada gravado.");
      if (AssetDatabase.LoadAssetAtPath<Shader>(SHADER) == null) return Fim(sb, $"RECUSADO: {SHADER} não existe/importado — o coordenador precisa aplicar o shader novo e abrir o editor. Nada gravado.");
    }
    // a cena fonte: aberta (usa como está, sem salvar) ou aditiva só para ler
    var cena = SceneManager.GetSceneByPath(FONTE); bool abri = false;
    if (!cena.IsValid() || !cena.isLoaded) { cena = EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Additive); abri = true; }
    try {
      var pecas = new List<Peca>(); int excluidos = 0, grandes = 0, total = 0;
      int exMonumento = 0, exCobertura = 0, exVazia = 0, semLeitura = 0; var nomesNovos = new List<string>();
      foreach (var raiz in cena.GetRootGameObjects().Where(g => RAIZES.Contains(g.name)).OrderBy(g => g.name))
        foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(false)) {
          total++;
          if (!r.enabled) continue;
          var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
          string cam = Caminho(r.transform).ToLowerInvariant();
          if (EXCLUI.Any(x => cam.Contains(x))) { excluidos++; continue; }
          var b = r.bounds;
          if (EXCLUI_MONUMENTO.Any(x => cam.Contains(x))) { exMonumento++; if (nomesNovos.Count < 60) nomesNovos.Add("monumento: " + cam); continue; }
          float lado = Mathf.Max(b.size.x, b.size.z);
          if (lado > COBERTURA_MIN && COBERTURA.Any(x => cam.Contains(x))) { exCobertura++; if (nomesNovos.Count < 60) nomesNovos.Add($"cobertura {lado:F0} m: " + cam); continue; }
          if (lado > VAZIA_LADO && lado <= GRANDE) {
            float razao = RazaoVolume(mf.sharedMesh, r, b);
            if (razao < 0f) semLeitura++;
            else if (razao < VAZIA_RAZAO) { exVazia++; if (nomesNovos.Count < 60) nomesNovos.Add($"vazia {lado:F0} m razão {razao:F3}: " + cam); continue; }
          }
          if (lado > GRANDE) { grandes++; continue; }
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
      var prismas = new List<Prisma>(); int baixos = 0, finos = 0, vazios = 0, quebrados = 0;
      foreach (var kv in grupos.OrderBy(k => Caminho(k.Key), System.StringComparer.Ordinal)) {
        float giro = kv.Key.eulerAngles.y;
        var q = Quaternion.Euler(0f, -giro, 0f);
        var qi = Quaternion.Euler(0f, giro, 0f);
        // retângulo (no giro do grupo) de cada peça
        var rcs = new List<Rc>(); float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        foreach (var p in kv.Value) {
          float a0 = float.MaxValue, a1 = float.MinValue, c0 = float.MaxValue, c1 = float.MinValue, py0 = float.MaxValue, py1 = float.MinValue;
          foreach (var c in p.cantos) {
            var l = q * c;
            a0 = Mathf.Min(a0, l.x); a1 = Mathf.Max(a1, l.x); c0 = Mathf.Min(c0, l.z); c1 = Mathf.Max(c1, l.z);
            py0 = Mathf.Min(py0, c.y); py1 = Mathf.Max(py1, c.y);
          }
          rcs.Add(new Rc { a0 = a0, a1 = a1, c0 = c0, c1 = c1, y0 = py0, y1 = py1 });
          x0 = Mathf.Min(x0, a0); x1 = Mathf.Max(x1, a1); z0 = Mathf.Min(z0, c0); z1 = Mathf.Max(z1, c1);
        }
        float tx = x1 - x0, tz = z1 - z0;
        int nx = tx > QUEBRA_LADO ? Mathf.CeilToInt(tx / SEGMENTO) : 1, nz = tz > QUEBRA_LADO ? Mathf.CeilToInt(tz / SEGMENTO) : 1;
        if (nx * nz > 1) quebrados++;
        for (int ix = 0; ix < nx; ix++) for (int iz = 0; iz < nz; iz++) {
          // célula (a do grupo inteiro quando não quebra); só as peças que tocam a célula, recortadas por ela
          float cx0 = x0 + tx * ix / nx, cx1 = x0 + tx * (ix + 1) / nx, cz0 = z0 + tz * iz / nz, cz1 = z0 + tz * (iz + 1) / nz;
          float bx0 = float.MaxValue, bx1 = float.MinValue, bz0 = float.MaxValue, bz1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue, somaArea = 0f;
          foreach (var rc in rcs) {
            float a0 = nx * nz > 1 ? Mathf.Max(rc.a0, cx0) : rc.a0, a1 = nx * nz > 1 ? Mathf.Min(rc.a1, cx1) : rc.a1;
            float c0 = nx * nz > 1 ? Mathf.Max(rc.c0, cz0) : rc.c0, c1 = nx * nz > 1 ? Mathf.Min(rc.c1, cz1) : rc.c1;
            if (a1 <= a0 || c1 <= c0) continue;
            bx0 = Mathf.Min(bx0, a0); bx1 = Mathf.Max(bx1, a1); bz0 = Mathf.Min(bz0, c0); bz1 = Mathf.Max(bz1, c1);
            y0 = Mathf.Min(y0, rc.y0); y1 = Mathf.Max(y1, rc.y1);
            somaArea += (a1 - a0) * (c1 - c0);
          }
          if (bx1 <= bx0) continue;   // célula sem peça
          float lx = bx1 - bx0, lz = bz1 - bz0, h = y1 - y0, area = lx * lz;
          if (h < ALTURA_MIN) { baixos++; continue; }
          if (Mathf.Min(lx, lz) < LADO_MIN) { finos++; continue; }
          if (somaArea < OCUPACAO * area) { vazios++; continue; }
          var planta = new Vector2[4];
          var loc = new[] { new Vector3(bx0, 0, bz0), new Vector3(bx0, 0, bz1), new Vector3(bx1, 0, bz1), new Vector3(bx1, 0, bz0) };   // horário visto de cima
          for (int i = 0; i < 4; i++) { var w = qi * loc[i]; planta[i] = new Vector2(w.x, w.z); }
          var cen = qi * new Vector3((bx0 + bx1) * 0.5f, 0f, (bz0 + bz1) * 0.5f);
          prismas.Add(new Prisma { centro = new Vector3(cen.x, (y0 + y1) * 0.5f, cen.z), planta = planta, y0 = y0, y1 = y1, area = area, volume = area * h,
                                   raio = 0.5f * Mathf.Sqrt(lx * lx + lz * lz), nome = Caminho(kv.Key) + (nx * nz > 1 ? $"#{ix}_{iz}" : "") });
        }
      }
      L($"NOVAS exclusões: monumento/estátua/arquibancada {exMonumento} peças; cobertura/estrutura > {COBERTURA_MIN} m {exCobertura}; caixa vazia (volume malha/caixa < {VAZIA_RAZAO}) {exVazia}; peças grandes sem leitura de malha {semLeitura}; grupos quebrados em caixas de até {SEGMENTO} m: {quebrados}");
      foreach (var n in nomesNovos) L("  excluída — " + n);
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
        for (int k = 0; k < 8; k++) { uv[v0 + k] = new Vector4(p.centro.x, p.centro.y, p.centro.z, p.raio); mn = Vector3.Min(mn, vs[v0 + k]); mx = Vector3.Max(mx, vs[v0 + k]); }   // w = raio da planta (o shader nunca deixa o prisma colado cobrir a tela)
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
      if (!gravar) { L($"[Horizonte] prismas={finais.Count} excluidos={exMonumento + exCobertura + exVazia} (conferir)"); return Fim(sb, "CONFERIR: nada gravado."); }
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
      int exTotal = exMonumento + exCobertura + exVazia;
      File.WriteAllText(RESUMO, $"excluidos={exTotal}");   // lido pelo HorizonteSilhuetas.cs (Resources/Horizonte/HorizonteResumo)
      AssetDatabase.ImportAsset(RESUMO);
      var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT);
      if (mat == null) { mat = new Material(AssetDatabase.LoadAssetAtPath<Shader>(SHADER)) { name = "HorizonteSilhueta" }; mat.enableInstancing = false; AssetDatabase.CreateAsset(mat, MAT); }
      AssetDatabase.SaveAssets();
      L($"GRAVADO: {MALHA}, {RESUMO} e {MAT}");
      L($"[Horizonte] prismas={finais.Count} excluidos={exTotal}");
      return Fim(sb, "ok");
    } finally {
      if (abri) EditorSceneManager.CloseScene(cena, true);
    }
  }

  static string Fim(StringBuilder sb, string s) {
    sb.AppendLine(s);
    try { File.WriteAllText(REL, sb.ToString()); } catch (System.Exception e) { sb.AppendLine("relatório não gravado: " + e.Message); }
    Debug.Log("[hz] " + sb.ToString().Replace("\n", " | "));
    return sb.ToString();
  }

  /// <summary>
  /// Volume da malha (soma de tetraedros com sinal, em valor absoluto, no espaço do mundo) dividido pelo volume da caixa do renderizador.
  /// -1 = malha ilegível (isReadable falso ou erro): a peça não é julgada por este critério.
  /// </summary>
  static float RazaoVolume(Mesh m, Renderer r, Bounds b) {
    try {
      if (m == null || !m.isReadable) return -1f;
      var vs = m.vertices; var ts = m.triangles; var mat = r.transform.localToWorldMatrix; double soma = 0;
      for (int i = 0; i + 2 < ts.Length; i += 3) {
        Vector3 p0 = mat.MultiplyPoint3x4(vs[ts[i]]), p1 = mat.MultiplyPoint3x4(vs[ts[i + 1]]), p2 = mat.MultiplyPoint3x4(vs[ts[i + 2]]);
        soma += Vector3.Dot(p0, Vector3.Cross(p1, p2)) / 6.0;
      }
      float caixa = Mathf.Max(b.size.x * b.size.y * b.size.z, 1e-3f);
      return (float)(System.Math.Abs(soma) / caixa);
    } catch (System.Exception) { return -1f; }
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

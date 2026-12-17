// 24/11/2026 (T26 b22_escada_fonte) — OS MESMOS 2 BoxCollider "T26_ColisorEscada" DO b20_escada, GRAVADOS NA CENA-FONTE
// Assets/PipaVerse/Cenas/ReeloCity.unity (150.822.497 bytes em 24/11 18:42), nas 89 Casa_<grupo>_EscadaMao_<id> de
// ReeloCityBairros/Bairro_Vila/Vila_Casas. POR QUÊ: no Play do EDITOR o jogo carrega a fonte inteira enquanto os setores não estão em
// dia (PlayCidade.Decidir -> GeradorCidade.EmDia), e a próxima geração de setores refaz as Perto_* A PARTIR DA FONTE: o que não está
// nela some. O b20_escada só grava em Setores/Perto_* (linha 115: podeGravar = caminho.Contains(SETORES)); com a fonte aberta ele
// LISTA as 89 e responde "CENA NÃO TOCADA (fora de Setores/Perto_)". Este arquivo é o par dele para a fonte.
// GEOMETRIA E CRITÉRIO: copiados sem mudança do b20_escada/t26_escada_colisor.cs (MenorLod, Avanco, CamadaDaParede, Caixa e as 5
// recusas). Esperado: 89 escadas, 85 ganham (170 caixas), 4 recusadas (4001, 4002, 4011, 4012). Outro número = NÃO grava.
// Rodar FORA do Play, com a trava do Unity contendo "RODADA_b22" ou "T26", Unity recém-aberto:
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b22_escada_fonte/t26_escada_fonte.cs" 900            (só lista)
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b22_escada_fonte/t26_escada_fonte_aplicar.cs" 900    (grava)
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b22_escada_fonte/t26_escada_fonte_desfazer.cs" 900   (tira)
// O rs.sh não passa argumento: o modo é a constante MODO (este arquivo = "conferir"; _aplicar.cs e _desfazer.cs são cópias geradas
// por compilar.py). TUDO acontece numa chamada só (abrir, contar, copiar, criar, contar, salvar, conferir no disco, voltar à cena de
// antes): a cena nunca fica suja entre duas chamadas, então fechar o Unity pela janela no meio não abre a pergunta "salvar?".
// SEGURANÇA, nesta ordem: fora do Play e sem compilar; trava; sem .PARAR_MEMORIA; nenhuma cena suja aberta; livre do PC >= 14 GB
// (GlobalMemoryStatusEx; número da outra sessão: p05_postes_fios/RODADA_24-11.md seção 3); abre a fonte; livre >= 4 GB (guarda do
// p05_fonte.sh); censo de objetos e componentes por tipo; cópia da cena e do .meta para rodada_b22_resultados/fonte_antes/ com tamanho
// e md5 conferidos (falhou = descarta sem salvar); cria; censo de novo — a diferença tem de ser SÓ +N GameObject, +N Transform e
// +N BoxCollider (qualquer outra = descarta sem salvar); salva; conta "m_Name: T26_ColisorEscada" no arquivo gravado.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  /// <summary>O tools/rs.sh NÃO passa argumento ao script: "conferir" = só lista; "aplicar" = grava; "desfazer" = remove o que o aplicar pôs.</summary>
  const string MODO = "desfazer";
  const string FONTE = "Assets/PipaVerse/Cenas/ReeloCity.unity";
  const string ABERTURA = "Assets/PipaVerse/Cenas/Abertura.unity";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/rodada_b22_resultados/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string PARAR = "D:/Pipa Verse/Pipa-Verse/tools/.PARAR_MEMORIA";
  /// <summary>Nome dos filhos criados: é por ele (e pelo pai Casa_*_EscadaMao_id) que o desfazer acha o que remover. Igual ao b20_escada.</summary>
  const string NOME = "T26_ColisorEscada";
  /// <summary>Avô obrigatório das escadas na fonte (medido no YAML em 24/11: as 89 estão em ReeloCityBairros/Bairro_Vila/Vila_Casas).</summary>
  const string PAI = "Vila_Casas";
  /// <summary>Livre mínimo do PC (GB) para abrir a fonte (outra sessão: 14 GB) e para seguir depois de aberta (p05_fonte.sh: 4 GB).</summary>
  const float LIVRE_ABRIR_GB = 14f, LIVRE_SEGUIR_GB = 4f;
  /// <summary>Resultado esperado do critério do b20_escada (prever.txt e a rodada das 19:05/20:56 nas Perto_*). Outro número = não grava.</summary>
  const int ESPERADO_ESCADAS = 89, ESPERADO_COM_CAIXA = 85, ESPERADO_RECUSADAS = 4;
  // ---- medidas do b20_escada, sem mudança
  const float SAPATA = 0.05f, MEIA_LATERAL = 0.025f, TOL = 0.01f, BASE = 0.25f, ABAIXO_DA_LAJE = 0.05f;
  static readonly System.Text.RegularExpressions.Regex RX = new System.Text.RegularExpressions.Regex(@"^Casa_.+_EscadaMao_(\d+)$");

  /// <summary>Uma escada que passou na conferência e vai ganhar as duas caixas.</summary>
  class Item { public Transform t; public PipaVerse.EscadaMaoDef e; public string linha; }

  [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
  struct MemEx { public uint tam, carga; public ulong fisTotal, fisLivre, pagTotal, pagLivre, virtTotal, virtLivre, virtExt; }
  [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
  static extern bool GlobalMemoryStatusEx(ref MemEx m);

  /// <summary>Memória física livre do PC em GB (o mesmo número do FreePhysicalMemory que o p05_fonte.sh lê); -1 se não deu para ler.</summary>
  static float LivreGB() {
    try { var m = new MemEx(); m.tam = (uint)System.Runtime.InteropServices.Marshal.SizeOf(typeof(MemEx)); return GlobalMemoryStatusEx(ref m) ? m.fisLivre / 1073741824f : -1f; }
    catch { return -1f; }
  }

  /// <summary>MeshFilter do menor LOD que tem malha (último nível do LODGroup para trás); sem LODGroup, o do próprio objeto. (b20_escada)</summary>
  static MeshFilter MenorLod(Transform t) {
    var lg = t.GetComponent<LODGroup>();
    if (lg != null) {
      var lods = lg.GetLODs();
      for (int i = lods.Length - 1; i >= 0; i--)
        foreach (var r in lods[i].renderers) {
          var f = r != null ? r.GetComponent<MeshFilter>() : null;
          if (f != null && f.sharedMesh != null) return f;
        }
    }
    var mf = t.GetComponent<MeshFilter>(); if (mf == null) mf = t.GetComponentInChildren<MeshFilter>(true);
    return mf != null && mf.sharedMesh != null ? mf : null;
  }

  /// <summary>Cantos da caixa da malha no mundo: maior avanço ao longo de d a partir de pe (plano horizontal) e altura máxima. (b20_escada)</summary>
  static float Avanco(MeshFilter mf, Vector3 pe, Vector3 d, out float yMax) {
    var mb = mf.sharedMesh.bounds; var W = mf.transform.localToWorldMatrix; yMax = float.MinValue; float a = float.MinValue;
    for (int q = 0; q < 8; q++) {
      var c = W.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((q & 1) == 0 ? -1f : 1f, (q & 2) == 0 ? -1f : 1f, (q & 4) == 0 ? -1f : 1f)));
      yMax = Mathf.Max(yMax, c.y); a = Mathf.Max(a, Vector3.Dot(new Vector3(c.x - pe.x, 0f, c.z - pe.z), d));
    }
    return a;
  }

  /// <summary>Camada da parede atrás da escada: 1º colisor que não é dela, nem uma "lateral", nem caixa nossa, num raio de fora para a parede. (b20_escada)</summary>
  static int CamadaDaParede(Transform t, PipaVerse.EscadaMaoDef e, out string como) {
    var origem = e.Pe + e.Normal * 0.8f + Vector3.up * ((e.topo + e.chao) * 0.5f);
    foreach (var h in Physics.RaycastAll(origem, -e.Normal, 1.3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) {
      if (h.collider.transform.IsChildOf(t) || h.collider.name == "lateral" || h.collider.name == NOME) continue;
      como = "raio:" + h.collider.name; return h.collider.gameObject.layer;
    }
    como = "mantida"; return t.gameObject.layer;
  }

  /// <summary>Cria uma caixa atrás da lateral do lado s (-1 ou +1), filha da escada desenhada, em medidas do MUNDO. (b20_escada)</summary>
  static void Caixa(Transform t, PipaVerse.EscadaMaoDef e, float s, int camada) {
    var n = e.Normal; var tg = new Vector3(e.nz, 0f, -e.nx); float prof = e.afasta - MEIA_LATERAL, y0 = e.chao + BASE, y1 = e.topo - ABAIXO_DA_LAJE;
    var go = new GameObject(NOME) { isStatic = t.gameObject.isStatic, layer = camada };
    go.transform.SetParent(t, true);
    var p = e.Pe + n * (prof * 0.5f) + tg * (e.meia_largura * s);
    go.transform.SetPositionAndRotation(new Vector3(p.x, (y0 + y1) * 0.5f, p.z), Quaternion.LookRotation(n, Vector3.up));
    float k = go.transform.lossyScale.x;   // escala uniforme conferida antes (senão a escada é recusada)
    go.AddComponent<BoxCollider>().size = new Vector3(2f * MEIA_LATERAL, y1 - y0, prof) / k;
  }

  /// <summary>Censo da cena: quantos GameObject e quantos componentes de cada tipo (script ausente conta como "(script ausente)").</summary>
  static Dictionary<string, int> Censo(Scene cena) {
    var d = new Dictionary<string, int>(); int gos = 0;
    foreach (var raiz in cena.GetRootGameObjects())
      foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
        gos++;
        foreach (var c in t.gameObject.GetComponents<Component>()) { string k = c == null ? "(script ausente)" : c.GetType().FullName; d.TryGetValue(k, out int v); d[k] = v + 1; }
      }
    d["GameObject"] = gos; return d;
  }

  /// <summary>Diferença depois - antes, só os tipos que mudaram, em ordem de nome: "BoxCollider +170; GameObject +170; ...".</summary>
  static string Diferenca(Dictionary<string, int> a, Dictionary<string, int> b, out Dictionary<string, int> dif) {
    dif = new Dictionary<string, int>();
    foreach (var k in a.Keys.Union(b.Keys)) { a.TryGetValue(k, out int x); b.TryGetValue(k, out int y); if (x != y) dif[k] = y - x; }
    return dif.Count == 0 ? "nenhuma" : string.Join("; ", dif.OrderBy(k => k.Key).Select(k => k.Key.Replace("UnityEngine.", "") + " " + k.Value.ToString("+0;-0")));
  }

  /// <summary>A diferença é exatamente n GameObject, n Transform e n BoxCollider (n com sinal) e mais nada?</summary>
  static bool SoCaixas(Dictionary<string, int> dif, int n) {
    if (n == 0) return dif.Count == 0;
    return dif.Count == 3 && dif.TryGetValue("GameObject", out int g) && g == n && dif.TryGetValue("UnityEngine.Transform", out int t) && t == n && dif.TryGetValue("UnityEngine.BoxCollider", out int b) && b == n;
  }

  static string Md5(string arq) { using (var m = System.Security.Cryptography.MD5.Create()) using (var f = File.OpenRead(arq)) return System.BitConverter.ToString(m.ComputeHash(f)).Replace("-", "").ToLower(); }

  /// <summary>Copia a fonte e o .meta para pasta/ReeloCity_carimbo.unity(.meta) e confere tamanho e md5. Devolve null se deu certo.</summary>
  static string Guardar(string pasta, string carimbo, out string destino, out string md5) {
    destino = null; md5 = null;
    try {
      Directory.CreateDirectory(pasta);
      foreach (var suf in new[] { "", ".meta" }) {
        string o = Path.GetFullPath(FONTE + suf), d = pasta + "ReeloCity_" + carimbo + ".unity" + suf;
        if (!File.Exists(o)) return "não existe " + o;
        File.Copy(o, d, false);
        if (new FileInfo(o).Length != new FileInfo(d).Length) return "cópia com tamanho diferente: " + d;
        string mo = Md5(o), md = Md5(d); if (mo != md) return "cópia com md5 diferente: " + d;
        if (suf == "") { destino = d; md5 = mo; }
      }
      return null;
    } catch (System.Exception ex) { return ex.GetType().Name + ": " + ex.Message; }
  }

  /// <summary>Quantas linhas "m_Name: T26_ColisorEscada" o arquivo gravado tem (lido linha a linha: 150 MB não vão inteiros para a memória).</summary>
  static int NoDisco() { int n = 0; foreach (var l in File.ReadLines(Path.GetFullPath(FONTE))) if (l.EndsWith("m_Name: " + NOME)) n++; return n; }

  /// <summary>Ponto de entrada do rs.sh. O texto devolvido não tem aspas (o rodada_b22.sh corta o resultado na primeira aspa).</summary>
  public static string Run() {
    bool aplicar = MODO == "aplicar", desfazer = MODO == "desfazer", grava = aplicar || desfazer;
    string rot = aplicar ? "FONTE_APLICAR" : desfazer ? "FONTE_DESFAZER" : "FONTE_LISTA";
    if (EditorApplication.isPlaying) return rot + " RECUSADO: dentro do Play — rodar fora do Play. Nada gravado.";
    if (EditorApplication.isCompiling) return rot + " RECUSADO: o editor está compilando. Nada gravado.";
    if (File.Exists(PARAR)) return rot + " RECUSADO: tools/.PARAR_MEMORIA existe. Nada gravado.";
    if (grava) {
      string dono = File.Exists(TRAVA) ? File.ReadAllText(TRAVA) : null;
      if (dono == null || !(dono.Contains("RODADA_b22") || dono.Contains("T26"))) return rot + " RECUSADO: sem a trava do Unity em nome de RODADA_b22/T26 (" + (dono == null ? "sem trava" : dono.Trim().Replace("\"", "'")) + "). Nada gravado.";
    }
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return rot + " RECUSADO: cena aberta com alteração não salva (" + SceneManager.GetSceneAt(i).name + "). Nada gravado.";
    if (!File.Exists(Path.GetFullPath(FONTE))) return rot + " RECUSADO: não existe " + FONTE;
    float livre0 = LivreGB();
    if (livre0 < LIVRE_ABRIR_GB) return rot + $" RECUSADO: livre do PC {livre0:0.0} GB < {LIVRE_ABRIR_GB:0} GB (abrir a fonte leva o Unity a 9,5–9,9 GB + 1,5–1,6 GB dos auxiliares). Nada aberto, nada gravado.";
    long disco = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(FONTE))).AvailableFreeSpace;
    if (disco < 2L * 1024 * 1024 * 1024) return rot + " RECUSADO: menos de 2 GB livres no disco para a cópia de segurança. Nada gravado.";

    Directory.CreateDirectory(SAIDA);
    var sb = new System.Text.StringBuilder(); var relogio = System.Diagnostics.Stopwatch.StartNew();
    string carimbo = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
    long bytesAntes = new FileInfo(Path.GetFullPath(FONTE)).Length;
    var ativa = SceneManager.GetActiveScene(); string voltar = ativa.path; int abertasAntes = SceneManager.sceneCount;
    bool jaAberta = SceneManager.GetSceneByPath(FONTE).IsValid() && SceneManager.GetSceneByPath(FONTE).isLoaded;
    string res = null; bool descartar = false;
    try {
      var cena = jaAberta ? SceneManager.GetSceneByPath(FONTE) : EditorSceneManager.OpenScene(FONTE, OpenSceneMode.Single);
      double tAbrir = relogio.Elapsed.TotalSeconds; float livre1 = LivreGB();
      sb.AppendLine($"fonte {FONTE} ({bytesAntes} bytes) {(jaAberta ? "já estava aberta" : $"aberta em {tAbrir:0} s")} | livre {livre0:0.0} -> {livre1:0.0} GB | raízes {cena.rootCount}");
      if (livre1 < LIVRE_SEGUIR_GB) { descartar = true; res = $"{rot} RECUSADO: com a fonte aberta o livre caiu a {livre1:0.0} GB (< {LIVRE_SEGUIR_GB:0}). Descartado, nada gravado."; }
      else {
        Physics.SyncTransforms();
        var antes = Censo(cena);
        var plano = new Dictionary<int, PipaVerse.EscadaMaoDef>(); foreach (var e in PipaVerse.EscadasMao.Todas) plano[e.id] = e;
        int total = 0, ja = 0, outroColisor = 0, recusadas = 0, semPlano = 0, semMalha = 0, semParede = 0, foraDoPai = 0;
        var fazer = new List<Item>(); var tirar = new List<GameObject>();
        foreach (var raiz in cena.GetRootGameObjects())
          foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
            var m = RX.Match(t.name); if (!m.Success) continue;
            string linha = t.name;
            if (!t.GetComponentsInParent<Transform>(true).Any(x => x != t && x.name == PAI)) { foraDoPai++; sb.AppendLine($"  FORA DE {PAI} (não mexida) {linha}"); continue; }
            total++;
            var nossos = new List<GameObject>(); foreach (Transform f in t) if (f.name == NOME) nossos.Add(f.gameObject);
            if (desfazer) { if (nossos.Count > 0) { tirar.AddRange(nossos); sb.AppendLine($"  TIRA     {linha} | {nossos.Count} caixa(s) {NOME}"); } continue; }
            if (nossos.Count > 0) { ja++; sb.AppendLine($"  JÁ TEM   {linha} | {nossos.Count} caixa(s) {NOME}"); continue; }
            var cols = t.GetComponentsInChildren<Collider>(true);
            if (cols.Length > 0) { outroColisor++; sb.AppendLine($"  OUTRO COLISOR (não mexida) {linha} | {string.Join(",", cols.Select(c => c.GetType().Name + ":" + c.name))}"); continue; }
            int id = int.Parse(m.Groups[1].Value);
            if (!plano.TryGetValue(id, out var e)) { semPlano++; sb.AppendLine($"  SEM PLANO (não mexida) {linha}"); continue; }
            var mf = MenorLod(t);
            if (mf == null) { semMalha++; sb.AppendLine($"  SEM MALHA (não mexida) {linha}"); continue; }
            // mesma conferência do b20_escada: o desenho está onde o plano diz? (frente, maior lado, topo, escala, tamanho mínimo)
            var n = e.Normal; var tg = new Vector3(e.nz, 0f, -e.nx);
            float frente = Avanco(mf, e.Pe, n, out float yMax), tras = -Avanco(mf, e.Pe, -n, out _), ladoA = Avanco(mf, e.Pe, tg, out _), ladoB = Avanco(mf, e.Pe, -tg, out _);
            float espF = e.afasta + SAPATA, espL = e.meia_largura + SAPATA; var ls = t.lossyScale;
            linha += $" | camada {t.gameObject.layer} | plano {id}: malha avança {tras:0.000}…{frente:0.000} m (gerador 0,000…{espF:0.000}), lados {ladoA:0.000}/{ladoB:0.000} m (gerador {espL:0.000}), topo {yMax:0.000} (laje {e.topo:0.000})";
            string porque = null;
            if (Mathf.Abs(frente - espF) > TOL) porque = "desenho fora do plano na direção da parede";
            else if (Mathf.Abs(Mathf.Max(ladoA, ladoB) - espL) > TOL) porque = "desenho deslocado de lado em relação à escada de agarrar";
            else if (Mathf.Abs(yMax - e.topo) > TOL) porque = "topo do desenho diferente do piso da laje";
            else if (Mathf.Abs(ls.x - ls.y) > 1e-4f || Mathf.Abs(ls.x - ls.z) > 1e-4f || ls.x < 1e-4f) porque = $"escala não uniforme {ls}";
            else if (e.topo - ABAIXO_DA_LAJE - (e.chao + BASE) < 0.3f || e.afasta - MEIA_LATERAL < 0.05f) porque = "escada curta ou rente demais para a caixa";
            if (porque != null) { recusadas++; sb.AppendLine($"  RECUSADA ({porque}; fica sem colisor) {linha}"); continue; }
            fazer.Add(new Item { t = t, e = e, linha = linha + $" | 2 caixas {2f * MEIA_LATERAL:0.000} x {e.topo - ABAIXO_DA_LAJE - e.chao - BASE:0.000} x {e.afasta - MEIA_LATERAL:0.000} m" });
          }
        string conta = $"escadas em {PAI} {total} (fora dele {foraDoPai}); já tinham {ja}; passam {fazer.Count}; recusadas {recusadas}; outro colisor {outroColisor}; sem plano {semPlano}; sem malha {semMalha}; plano {plano.Count}";
        bool esperado = total == ESPERADO_ESCADAS && fazer.Count + ja == ESPERADO_COM_CAIXA && recusadas == ESPERADO_RECUSADAS && outroColisor == 0 && semPlano == 0 && semMalha == 0;
        if (desfazer) {
          int k = tirar.Count;
          if (k == 0) res = $"{rot}: 0 caixas {NOME} na fonte — nada a tirar, nada gravado | {conta}";
          else {
            string erro = Guardar(SAIDA + "fonte_antes_desfazer/", carimbo, out string copia, out string md5a);
            if (erro != null) { descartar = true; res = $"{rot} NÃO GRAVOU: cópia de segurança falhou ({erro}). Fonte intacta."; }
            else {
              foreach (var go in tirar) Object.DestroyImmediate(go);
              var depois = Censo(cena); string dif = Diferenca(antes, depois, out var d);
              if (!SoCaixas(d, -k)) { descartar = true; res = $"{rot} NÃO GRAVOU: o censo mudou além das caixas (esperado só -{k} GameObject/Transform/BoxCollider; veio: {dif}). Descartado, fonte intacta."; }
              else {
                EditorSceneManager.MarkSceneDirty(cena); double t0 = relogio.Elapsed.TotalSeconds;
                if (!EditorSceneManager.SaveScene(cena)) { descartar = true; res = $"{rot} NÃO SALVOU (SaveScene devolveu falso). Cópia de antes: {copia}"; }
                else {
                  int nd = NoDisco(); long b1 = new FileInfo(Path.GetFullPath(FONTE)).Length;
                  res = $"{rot} OK: caixas removidas {k}; censo: {dif}; no arquivo gravado {nd} {NOME} (tem de ser 0); {bytesAntes} -> {b1} bytes; md5 antes {md5a} depois {Md5(Path.GetFullPath(FONTE))}; salvar {relogio.Elapsed.TotalSeconds - t0:0} s; cópia {copia}";
                  if (nd != 0) res = res.Replace(rot + " OK", rot + " ERRO_DISCO");
                }
              }
            }
          }
        } else if (!aplicar) {
          foreach (var it in fazer) sb.AppendLine("  GANHARIA " + it.linha);
          res = $"{rot} (nada gravado): {conta} | {(esperado ? "É o esperado (89 / 85 / 4): pode aplicar" : "DIFERENTE do esperado (89 / 85 / 4): o aplicar vai RECUSAR")}";
        } else if (!esperado) {
          res = $"{rot} NÃO GRAVOU: resultado diferente do esperado (89 escadas / 85 com caixa / 4 recusadas) — {conta}. Fonte intacta.";
        } else if (fazer.Count == 0) {
          res = $"{rot} OK: as {ja} já tinham as caixas — nada a criar, nada gravado | {conta} | no arquivo {NoDisco()} {NOME}";
        } else {
          int k = 2 * fazer.Count;
          string erro = Guardar(SAIDA + "fonte_antes/", carimbo, out string copia, out string md5a);
          if (erro != null) { descartar = true; res = $"{rot} NÃO GRAVOU: cópia de segurança falhou ({erro}). Fonte intacta."; }
          else {
            foreach (var it in fazer) {
              int camada = CamadaDaParede(it.t, it.e, out string como); if (como == "mantida") semParede++;
              Caixa(it.t, it.e, -1f, camada); Caixa(it.t, it.e, 1f, camada);
              sb.AppendLine($"  GANHOU   {it.linha} | camada das caixas {camada} ({como})");
            }
            var depois = Censo(cena); string dif = Diferenca(antes, depois, out var d);
            if (!SoCaixas(d, k)) { descartar = true; res = $"{rot} NÃO GRAVOU: o censo mudou além das caixas (esperado só +{k} GameObject/Transform/BoxCollider; veio: {dif}). Descartado, fonte intacta."; }
            else if (LivreGB() < LIVRE_SEGUIR_GB) { descartar = true; res = $"{rot} NÃO GRAVOU: livre {LivreGB():0.0} GB < {LIVRE_SEGUIR_GB:0} antes de salvar. Descartado, fonte intacta."; }
            else {
              EditorSceneManager.MarkSceneDirty(cena); double t0 = relogio.Elapsed.TotalSeconds;
              if (!EditorSceneManager.SaveScene(cena)) { descartar = true; res = $"{rot} NÃO SALVOU (SaveScene devolveu falso). Cópia de antes: {copia}"; }
              else {
                int nd = NoDisco(); long b1 = new FileInfo(Path.GetFullPath(FONTE)).Length; int quer = k + 2 * ja;
                res = $"{rot} OK: escadas que ganharam {fazer.Count} (caixas criadas {k}); já tinham {ja}; recusadas {recusadas}; camada mantida por não achar a parede {semParede}; censo: {dif}; no arquivo gravado {nd} {NOME} (tem de ser {quer}); {bytesAntes} -> {b1} bytes; md5 antes {md5a} depois {Md5(Path.GetFullPath(FONTE))}; salvar {relogio.Elapsed.TotalSeconds - t0:0} s; cópia {copia}";
                if (nd != quer) res = res.Replace(rot + " OK", rot + " ERRO_DISCO");
              }
            }
          }
        }
        sb.Insert(0, "censo antes: " + string.Join("; ", antes.OrderBy(k => k.Key).Select(k => k.Key.Replace("UnityEngine.", "") + " " + k.Value)) + System.Environment.NewLine);
      }
    } catch (System.Exception ex) { descartar = true; res = $"{rot} ERRO {ex.GetType().Name}: {ex.Message.Replace("\"", "'")} — descartado sem salvar (se o erro veio depois do SaveScene, conferir o md5 com a cópia de fonte_antes/)"; sb.AppendLine(ex.ToString()); }
    // volta à cena de antes. OpenScene(Single) por script descarta o que não foi salvo, sem perguntar (mesmo caminho do p05_descartar.cs).
    string voltou = "fonte continua aberta (já estava)";
    try {
      if (!jaAberta || descartar) {
        string alvo = jaAberta ? FONTE : (!string.IsNullOrEmpty(voltar) && voltar != FONTE && File.Exists(Path.GetFullPath(voltar)) ? voltar : ABERTURA);
        var c = EditorSceneManager.OpenScene(alvo, OpenSceneMode.Single); voltou = "voltou a " + c.name + (abertasAntes > 1 ? $" (havia {abertasAntes} cenas abertas: só a ativa foi reaberta)" : "");
      }
    } catch (System.Exception ex) { voltou = "NÃO voltou à cena de antes: " + ex.Message.Replace("\"", "'"); }
    res += $" | {voltou} | total {relogio.Elapsed.TotalSeconds:0} s | livre no fim {LivreGB():0.0} GB";
    File.WriteAllText(SAIDA + (aplicar ? "t26_escada_fonte_aplicar_saida.txt" : desfazer ? "t26_escada_fonte_desfazer_saida.txt" : "t26_escada_fonte_saida.txt"), $"{System.DateTime.Now:dd/MM/yyyy HH:mm:ss} {res}{System.Environment.NewLine}{sb}");
    return res;
  }
}

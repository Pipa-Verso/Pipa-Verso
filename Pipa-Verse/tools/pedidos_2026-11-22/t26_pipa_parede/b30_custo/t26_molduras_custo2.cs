// 25/11/2026 (T26 b30) — CUSTO DE FÍSICA DAS MOLDURAS DE JANELA, 2ª MEDIDA (a de b25_fita/t26_molduras_custo.cs ficou inconclusiva:
// ver b30_custo/analise.txt). Rodar COM o Play ligado, jogador PARADO na Vila (não teleporta, não cria nem destrói objeto, não grava):
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b30_custo/t26_molduras_custo2.cs" 60
// Volta na hora ("INICIADA_OK ..."); o trabalho corre em EditorApplication.update; resultado em b30_custo/molduras_custo2.txt (1ª linha
// "EM ANDAMENTO" enquanto mede; pronto = linha "CUSTO DAS MOLDURAS: X ms/quadro ± Y (limite 0,3) — CONCLUSIVO/INCONCLUSIVO") e
// b30_custo/molduras_custo2_quadros.csv (um registro por quadro das fases VÁLIDAS).
// O QUE MUDA em relação ao b25:
//  (a) STREAMING TRAVADO PELA ASSINATURA: só começa quando a assinatura dos setores (cenas do SceneManager, CenasSetores.Carregadas,
//      TotalCargas, TotalDescargas) e o nº de molduras ligadas ficam IGUAIS por 3 s (até 8 s; senão ABORTA com o motivo). Cada fase
//      confere a assinatura no começo e no fim: se mudou, o PAR inteiro é descartado e repetido (enquanto houver tempo).
//      A PAUSA do componente StreamingSetores (Behaviour.enabled=false; o arquivo não tem flag de pausa própria) ficou OPCIONAL e
//      DESLIGADA por padrão desde 25/11: na rodada das 07:44 o Play caiu 7 s depois da pausa (causa não identificada: o Editor.log
//      foi regravado pela sessão seguinte). Só pausa se existir o arquivo vazio b30_custo/PAUSAR_STREAMING.
//  (a2) CONFERÊNCIA nos primeiros segundos, que ABORTA com o motivo escrito (linha CONFERÊNCIA): molduras ligadas = todas as
//      carregadas, setores parados, jogo andando (timeScale, quadros), marcadores do Profiler com amostra, raios acertando moldura,
//      pausa do streaming efetiva (se pedida). Linha "MEDIU n pares" antes de qualquer número; com n < 6 a linha final é
//      "CUSTO DAS MOLDURAS: NÃO MEDIDO — ..." (sem número e sem veredito). Se alguém tirar o editor do Play, a pilha do
//      ExitingPlayMode vai para a linha "QUEM SAIU DO PLAY" e para o Editor.log.
//  (b) 8 PARES curtos e intercalados em vez de 2 fases longas: par 1 = COM,SEM; par 2 = SEM,COM; par 3 = COM,SEM … (ABBA), 2,5 s por
//      fase + 0,25 s de assentamento fora da medida. A deriva lenta (o jogo ficando mais pesado/leve) entra com sinal trocado nos
//      pares vizinhos e some na mediana.
//  (c) SIMULAÇÃO POR PASSO FIXO: no editor o quadro dura ~40 ms = 2 a 3 passos de física por quadro, e o nº de passos muda com o
//      tamanho do quadro; a física "por quadro" sobe e desce com ele (foi o ruído do b25). Aqui: ms de física por PASSO =
//      soma do marcador na fase / passos da fase (passos = avanço de Time.fixedTime / fixedDeltaTime), e o custo por quadro =
//      diferença por passo x passos por quadro medidos no par. Também sai o custo a 60 qps (1 passo por quadro).
//      ESTATÍSTICA: uma diferença COM−SEM por par; resultado = MEDIANA das diferenças; intervalo = [2ª menor; 2ª maior] com 8 pares
//      (cobre a mediana verdadeira com 93 %; com 6 ou 7 pares = [mín; máx], 97 a 98 %); também mín e máx. CONCLUSIVO só com
//      >= 6 pares válidos e meia-largura do intervalo < 0,1 ms.
//  (d) 400 consultas por quadro miradas em moldura (iguais às do b25: pior caso) + MEDIDA REALISTA se houver: os contadores
//      PipaVerse.CaudaFisica.custoTicks/custoQuadros/custoConsultas (o "cauda com cenário perto: X ms por quadro" do teste da fita)
//      são lidos por reflexão no começo e no fim de cada fase. Só existem com o b19 --partes fita aplicado e só andam com uma pipa
//      no ar perto de parede; sem isso a linha diz "SEM MEDIDA" e o custo fica nas 400 consultas.
//  (e) RESTAURA SEMPRE (colisores enabled=true só nos que ESTE script desligou; StreamingSetores.enabled=true se ESTE script desligou):
//      no fim, em erro, no tempo máximo (50 s), ao sair do Play e antes de recarregar os scripts. Reserva: t26_molduras_religar2.cs.
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using Unity.Profiling; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b30_custo/";
  const string SAIDA = PASTA + "molduras_custo2.txt", CSV = PASTA + "molduras_custo2_quadros.csv", MARCA_PAUSA = PASTA + "PAUSAR_STREAMING";
  const double FASE_S = 2.5, ASSENTA_S = 0.25, ESTAVEL_S = 3.0, ESPERA_MAX_S = 8.0, ESPERA_PASSO_S = 0.5, TEMPO_MAXIMO_S = 50.0, FOLGA_FIM_S = 0.4;
  const int N_PARES = 8, PARES_MINIMOS = 6, N_RAIOS = 200, N_ESFERAS = 200, N_ALVOS = 3, QUADROS_MINIMOS = 25, CAUDA_QUADROS_MINIMOS = 20;
  const float LIMITE_MS = 0.3f, MEIA_LARGURA_MAX_MS = 0.1f, RAIO_ESFERA = 0.05f, DIST_RAIO = 2.0f, FOLGA_RAIO = 0.5f;
  static readonly string[] MARCAS = { "Physics.Simulate", "FixedUpdate.PhysicsFixedUpdate" };
  const int R_SIM = 0, R_FIXED = 1;
  const int M_QUADRO = 0, M_SIM = 1, M_FIXED = 2, M_RAIO = 3, M_ESFERA = 4, M_CONSULTAS = 5, NM = 6;

  /// <summary>O que uma fase (COM ou SEM) de um par mediu.</summary>
  sealed class Fase {
    public readonly List<float>[] m = new List<float>[NM]; public int passos, ligados, sumiram, cenas, acertos, naMoldura, esferas, desligou;
    public double somaSim, somaFixed; public long caudaTicks; public int caudaQuadros, caudaConsultas; public string assinatura = "";
    public readonly System.Text.StringBuilder csv = new System.Text.StringBuilder(8192);
    public Fase() { for (int i = 0; i < NM; i++) m[i] = new List<float>(128); }
    public int Quadros => m[M_QUADRO].Count;
  }

  static readonly List<MeshCollider> nossos = new List<MeshCollider>(), desligados = new List<MeshCollider>();
  static readonly HashSet<Collider> conjunto = new HashSet<Collider>();
  static readonly Vector3[] rO = new Vector3[N_RAIOS], rD = new Vector3[N_RAIOS], eC = new Vector3[N_ESFERAS];
  static Fase[][] pares; static Fase atual; static ProfilerRecorder[] rec; static readonly float[] amostra = new float[NM];
  static System.Text.StringBuilder notas;
  static double t0, tFase, proxima, tEstavel; static int par, pos, ultimoQuadro, nAnterior, mascara, paresOk, descartados;
  static float ultimoFixed; static bool contouFase, armado, terminou, emEspera, pausouStreaming;
  static int guarn, outros, malhaIgual, ligadosInicio, religadosAntes;
  static string alvosTxt = "", posTxt = "", assinAnterior = "", streamingTxt = "", conferenciaTxt = "", pilhaSaida = "";
  static int confQuadros, confFixed, confSim, confQuadroVisto;
  static PipaVerse.Mundo.StreamingSetores streaming;
  static System.Reflection.FieldInfo cTicks, cQuadros, cConsultas; static long caudaT0; static int caudaQ0, caudaC0;

  static string N(double v) => v.ToString("0.000", CultureInfo.InvariantCulture);
  /// <summary>Ordem ABBA: nos pares 1, 3, 5, 7 a 1ª fase é COM; nos pares 2, 4, 6, 8 a 1ª fase é SEM.</summary>
  static bool ComColisor(int p, int posicao) => (p % 2 == 0) == (posicao == 0);

  /// <summary>O objeto em que o _aplicar pôs o colisor: o do MeshFilter do filho LOD2; sem LOD2 (ou sem malha), o do LOD0; senão o 1º da guarnição.</summary>
  static MeshFilter FiltroDoAplicar(Transform g) {
    var l2 = g.Find("LOD2"); var mf = l2 != null ? l2.GetComponent<MeshFilter>() : null;
    if (mf != null && mf.sharedMesh != null) return mf;
    var l0 = g.Find("LOD0"); return l0 != null ? l0.GetComponent<MeshFilter>() : g.GetComponentInChildren<MeshFilter>(true);
  }

  /// <summary>Lê as cenas CARREGADAS: guarnições de janela, os MeshCollider nossos (em <c>nossos</c>) e os outros colisores dentro delas.</summary>
  static void Coletar() {
    nossos.Clear(); guarn = 0; outros = 0; malhaIgual = 0;
    for (int i = 0; i < SceneManager.sceneCount; i++) {
      var s = SceneManager.GetSceneAt(i); if (!s.isLoaded) continue;
      foreach (var raiz in s.GetRootGameObjects())
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
          if (!t.name.StartsWith("Guarnicao_") || !t.name.EndsWith("_janela")) continue;
          guarn++; var mf = FiltroDoAplicar(t);
          foreach (var c in t.GetComponentsInChildren<Collider>(true)) {
            var mc = c as MeshCollider;
            if (mc != null && mf != null && mc.gameObject == mf.gameObject) { nossos.Add(mc); if (mc.sharedMesh == mf.sharedMesh) malhaIgual++; }
            else outros++;
          }
        }
    }
    conjunto.Clear(); foreach (var mc in nossos) if (mc != null) conjunto.Add(mc);
  }

  /// <summary>Quantos dos nossos estão valendo para a física; <paramref name="sumiram"/> = destruídos (setor descarregado).</summary>
  static int Ligados(out int sumiram) {
    int n = 0; sumiram = 0;
    foreach (var mc in nossos) { if (mc == null) { sumiram++; continue; } if (mc.enabled && mc.gameObject.activeInHierarchy) n++; }
    return n;
  }

  static int Desligar() {
    int n = 0;
    foreach (var mc in nossos) if (mc != null && mc.enabled) { mc.enabled = false; desligados.Add(mc); n++; }
    return n;
  }

  /// <summary>Religa SÓ os que este script desligou. Chamado no fim, em erro, ao sair do Play e antes de recarregar os scripts.</summary>
  static int Religar() {
    int n = 0;
    foreach (var mc in desligados) if (mc != null && !mc.enabled) { mc.enabled = true; n++; }
    desligados.Clear(); return n;
  }

  /// <summary>Estado dos setores: muda quando qualquer cena entra ou sai (mesmo que a contagem volte ao mesmo número).</summary>
  static string Assinatura() =>
    SceneManager.sceneCount + " cenas, " + PipaVerse.Mundo.CenasSetores.Carregadas + " de setor, cargas " + PipaVerse.Mundo.CenasSetores.TotalCargas + ", descargas " + PipaVerse.Mundo.CenasSetores.TotalDescargas;

  /// <summary>Desliga o componente StreamingSetores (não há flag de pausa própria no arquivo). Não mexe se o jogador está sendo segurado.</summary>
  static void PausarStreaming() {
    if (!System.IO.File.Exists(MARCA_PAUSA)) { streamingTxt = "NÃO pausado (padrão desde a rodada de 25/11 07:44, em que o Play caiu 7 s depois da pausa e o Editor.log se perdeu: a pausa era a única ação nova em relação ao b25; para pausar, criar o arquivo vazio b30_custo/PAUSAR_STREAMING); a trava é a assinatura dos setores conferida em cada fase"; return; }
    streaming = Object.FindFirstObjectByType<PipaVerse.Mundo.StreamingSetores>();
    if (streaming == null) { streamingTxt = "componente StreamingSetores NÃO encontrado: sem pausa (vale a conferência por fase)"; return; }
    if (!streaming.enabled) { streamingTxt = "StreamingSetores já estava desligado: não mexi"; return; }
    if (PipaVerse.Mundo.StreamingSetores.Segurando) { streamingTxt = "jogador sendo segurado (StreamingSetores.Segurando): NÃO pausei (vale a conferência por fase)"; return; }
    streaming.enabled = false; pausouStreaming = true; streamingTxt = "PAUSADO durante a medida (StreamingSetores.enabled=false)";
  }

  static bool RestaurarStreaming() {
    if (!pausouStreaming) return true; pausouStreaming = false;
    if (streaming == null) return false;   // destruído: só acontece saindo do Play
    streaming.enabled = true; return streaming.enabled;
  }

  /// <summary>Direção k de n numa esfera (espiral áurea): pontos fixos, iguais em toda fase.</summary>
  static Vector3 Espiral(int k, int n) {
    float y = 1f - 2f * (k + 0.5f) / n, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = k * 2.3999632f;
    return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
  }

  static long Triangulos(Mesh m) {
    if (m == null) return 0; long n = 0;
    for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s) / 3;
    return n;
  }

  /// <summary>Escolhe as molduras mais próximas do jogador e fixa os 200 raios (de 2 m de fora para o centro) e as 200 esferas (sobre o elipsoide da caixa da moldura).</summary>
  static bool Preparar(Vector3 jogador) {
    var cand = new List<MeshCollider>();
    foreach (var mc in nossos) if (mc != null && mc.enabled && mc.gameObject.activeInHierarchy) cand.Add(mc);
    if (cand.Count == 0) return false;
    cand.Sort((a, b) => (a.bounds.center - jogador).sqrMagnitude.CompareTo((b.bounds.center - jogador).sqrMagnitude));
    int na = Mathf.Min(N_ALVOS, cand.Count); var cx = new Bounds[na]; alvosTxt = "";
    for (int i = 0; i < na; i++) {
      cx[i] = cand[i].bounds; var g = cand[i].transform.parent != null ? cand[i].transform.parent : cand[i].transform;
      alvosTxt += (i > 0 ? "; " : "") + g.name + " [" + cand[i].gameObject.scene.name + "] a " + N((cx[i].center - jogador).magnitude) + " m, " + Triangulos(cand[i].sharedMesh) + " triângulos";
    }
    for (int k = 0; k < N_RAIOS; k++) { var b = cx[k % na]; var d = Espiral(k, N_RAIOS); rO[k] = b.center + d * DIST_RAIO; rD[k] = -d; }
    for (int k = 0; k < N_ESFERAS; k++) { var b = cx[k % na]; eC[k] = b.center + Vector3.Scale(Espiral(k, N_ESFERAS), b.extents); }
    return true;
  }

  /// <summary>As 400 consultas fixas, cronometradas (ms). Devolve também quantas acertaram.</summary>
  static void Consultas(out float msRaio, out float msEsfera, out int acertos, out int tocam) {
    acertos = 0; tocam = 0; RaycastHit h;
    long a = System.Diagnostics.Stopwatch.GetTimestamp();
    for (int k = 0; k < N_RAIOS; k++) if (Physics.Raycast(rO[k], rD[k], out h, DIST_RAIO + FOLGA_RAIO, mascara, QueryTriggerInteraction.Ignore)) acertos++;
    long b = System.Diagnostics.Stopwatch.GetTimestamp();
    for (int k = 0; k < N_ESFERAS; k++) if (Physics.CheckSphere(eC[k], RAIO_ESFERA, mascara, QueryTriggerInteraction.Ignore)) tocam++;
    long c = System.Diagnostics.Stopwatch.GetTimestamp();
    double f = 1000.0 / System.Diagnostics.Stopwatch.Frequency; msRaio = (float)((b - a) * f); msEsfera = (float)((c - b) * f);
  }

  /// <summary>Contadores da cauda (só existem com a fita do b19 aplicada): lidos por reflexão para o script compilar com ou sem eles.</summary>
  static bool LerCauda(out long ticks, out int quadros, out int consultas) {
    ticks = 0; quadros = 0; consultas = 0; if (cTicks == null || cQuadros == null) return false;
    ticks = System.Convert.ToInt64(cTicks.GetValue(null)); quadros = System.Convert.ToInt32(cQuadros.GetValue(null));
    if (cConsultas != null) consultas = System.Convert.ToInt32(cConsultas.GetValue(null));
    return true;
  }

  static void IniciarFase(int p, int posicao) {
    par = p; pos = posicao; tFase = EditorApplication.timeSinceStartup; contouFase = false;
    atual = new Fase(); pares[p][ComColisor(p, posicao) ? 0 : 1] = atual;
    if (ComColisor(p, posicao)) Religar(); else atual.desligou = Desligar();
  }

  /// <summary>Uma vez por fase, depois do assentamento e fora da medida: assinatura dos setores, colisores ligados e o que as consultas acertam.</summary>
  static void ContarFase() {
    atual.assinatura = Assinatura(); atual.cenas = SceneManager.sceneCount; atual.ligados = Ligados(out atual.sumiram);
    int ac = 0, mo = 0, es = 0; RaycastHit h;
    for (int k = 0; k < N_RAIOS; k++) if (Physics.Raycast(rO[k], rD[k], out h, DIST_RAIO + FOLGA_RAIO, mascara, QueryTriggerInteraction.Ignore)) { ac++; if (conjunto.Contains(h.collider)) mo++; }
    for (int k = 0; k < N_ESFERAS; k++) if (Physics.CheckSphere(eC[k], RAIO_ESFERA, mascara, QueryTriggerInteraction.Ignore)) es++;
    atual.acertos = ac; atual.naMoldura = mo; atual.esferas = es;
    LerCauda(out caudaT0, out caudaQ0, out caudaC0); ultimoFixed = Time.fixedTime;
  }

  static float Mediana(List<float> v) {
    if (v == null || v.Count == 0) return 0f; var o = new List<float>(v); o.Sort(); int n = o.Count;
    return n % 2 == 1 ? o[n / 2] : 0.5f * (o[n / 2 - 1] + o[n / 2]);
  }

  /// <summary>Mediana das diferenças por par, com intervalo por estatísticas de ordem: 8 pares ou mais = [2ª menor; 2ª maior]; menos = [mín; máx].</summary>
  static void Resumo(List<float> d, out float med, out float lo, out float hi, out float min, out float max) {
    med = lo = hi = min = max = 0f; if (d.Count == 0) return;
    var o = new List<float>(d); o.Sort(); int n = o.Count; med = Mediana(o); min = o[0]; max = o[n - 1];
    int k = n >= 8 ? 1 : 0; lo = o[k]; hi = o[n - 1 - k];
  }

  static string Linha(string nome, List<float> d) {
    float med, lo, hi, min, max; Resumo(d, out med, out lo, out hi, out min, out max);
    return $"{nome}: mediana {N(med)}; intervalo [{N(lo)}; {N(hi)}] (meia-largura {N((hi - lo) * 0.5f)}); mín {N(min)}; máx {N(max)}; {d.Count} pares";
  }

  static void Soltar() {
    EditorApplication.update -= Tick; EditorApplication.playModeStateChanged -= AoMudarPlay; AssemblyReloadEvents.beforeAssemblyReload -= AoRecarregar; armado = false;
    if (rec != null) foreach (var r in rec) if (r.Valid) r.Dispose();
  }

  static bool ParValido(int p) => pares[p][0] != null && pares[p][1] != null && pares[p][0].Quadros >= QUADROS_MINIMOS && pares[p][1].Quadros >= QUADROS_MINIMOS && p < paresOk;

  /// <summary>Fecha a medição por QUALQUER caminho: religa os colisores, religa o streaming, solta os ganchos e grava o relatório.</summary>
  static void Fim(string motivo, bool completa) {
    if (terminou) return; terminou = true;
    int religados = 0, ligadosFim = -1, sumiramFim = 0; string erroFim = ""; bool streamingOk = true; bool pausou = pausouStreaming;
    try { religados = Religar(); ligadosFim = Ligados(out sumiramFim); } catch (System.Exception ex) { erroFim = " | ERRO AO RELIGAR: " + ex.Message; }
    try { streamingOk = RestaurarStreaming(); } catch (System.Exception ex) { streamingOk = false; erroFim += " | ERRO AO RELIGAR O STREAMING: " + ex.Message; }
    bool fixedValido = rec != null && rec[R_FIXED].Valid, simValido = rec != null && rec[R_SIM].Valid;
    Soltar();
    var sb = new System.Text.StringBuilder(); var csv = new System.Text.StringBuilder(1 << 16);
    sb.AppendLine($"T26 b30 — CUSTO DE FÍSICA DAS MOLDURAS DE JANELA (MeshCollider LOD2), 2ª medida — {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} — {motivo}{erroFim}");
    sb.AppendLine($"jogador {posTxt}; setores no fim: {Assinatura()}; Physics.simulationMode {Physics.simulationMode}; fixedDeltaTime {N(Time.fixedDeltaTime)} s; maximumDeltaTime {N(Time.maximumDeltaTime)} s; timeScale {N(Time.timeScale)}; {N_PARES} pares ABBA de 2 x {N(FASE_S)} s (+{N(ASSENTA_S)} s de assentamento fora da medida); duração {N(EditorApplication.timeSinceStartup - t0)} s");
    sb.AppendLine($"MOLDURAS: guarnições de janela carregadas {guarn}; com MeshCollider nosso {nossos.Count} (malha igual à do filtro em {malhaIgual}); ligados no início {ligadosInicio}; religadas no fim {religados}; ligados depois de restaurar {ligadosFim} (destruídos por descarga de setor {sumiramFim}); outros colisores dentro das guarnições (não tocados) {outros}; religados de uma chamada anterior {religadosAntes}");
    sb.AppendLine($"RESTAURADO: {(ligadosFim >= 0 && ligadosFim + sumiramFim >= ligadosInicio && streamingOk ? "sim" : "CONFERIR")} (colisores ligados {ligadosFim} + destruídos {sumiramFim} x {ligadosInicio} no início; streaming {(pausou ? (streamingOk ? "religado" : "NÃO RELIGADO") : "não foi pausado")})");
    sb.AppendLine($"STREAMING: {streamingTxt}; pares descartados e repetidos por mudança de cena {descartados}");
    sb.AppendLine($"CONSULTAS por quadro: {N_RAIOS} Physics.Raycast ({N(DIST_RAIO + FOLGA_RAIO)} m) + {N_ESFERAS} Physics.CheckSphere (raio {N(RAIO_ESFERA)} m), máscara Tri.MascaraCenario, pontos fixos em volta de: {alvosTxt}");
    sb.AppendLine($"CONFERÊNCIA: {(conferenciaTxt.Length > 0 ? conferenciaTxt : "não chegou ao fim (" + motivo + ")")}");
    if (notas != null && notas.Length > 0) sb.Append(notas);
    if (pilhaSaida.Length > 0) sb.AppendLine("QUEM SAIU DO PLAY (pilha no ExitingPlayMode): " + pilhaSaida.Replace("\r", "").Replace("\n", " | "));
    sb.AppendLine($"MEDIU {paresOk} pares válidos de {N_PARES} (mínimo para qualquer veredito: {PARES_MINIMOS}); descartados {descartados}; fim: {motivo}");
    var dPasso = new List<float>(); var dSimQ = new List<float>(); var dCons = new List<float>(); var dTot = new List<float>(); var dTot60 = new List<float>(); var dQuadro = new List<float>(); var dCauda = new List<float>();
    int semColisorLigado = 0, semAcertoMoldura = 0, caudaPares = 0; bool temCauda = cTicks != null && cQuadros != null; long caudaQuadrosTotal = 0;
    double tk = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
    string marca = fixedValido ? MARCAS[R_FIXED] : simValido ? MARCAS[R_SIM] : "sem marcador válido";
    if (pares != null && paresOk > 0) {
      csv.Append("par;ordem no par;estado;quadro;quadro ms;passos fixos;Physics.Simulate ms;FixedUpdate.PhysicsFixedUpdate ms;200 Raycast ms;200 CheckSphere ms;consultas (400) ms\n");
      sb.AppendLine(); sb.AppendLine($"simulação = marcador {marca}; por PASSO = soma do marcador na fase / passos fixos da fase");
      sb.AppendLine("par; ordem; cenas; quadros COM/SEM; colisores ligados COM/SEM; raios cujo 1º acerto é moldura COM/SEM; quadro mediana COM/SEM; passos por quadro COM/SEM; simulação por passo COM/SEM; consultas mediana COM/SEM; DIF simulação por passo; DIF simulação por quadro; DIF consultas; DIF TOTAL por quadro");
      for (int p = 0; p < N_PARES; p++) {
        if (!ParValido(p)) continue; var a = pares[p][0]; var b = pares[p][1];
        csv.Append(a.csv).Append(b.csv);
        double sa = fixedValido ? a.somaFixed : a.somaSim, sbb = fixedValido ? b.somaFixed : b.somaSim;
        float pa = a.passos > 0 ? (float)(sa / a.passos) : 0f, pb = b.passos > 0 ? (float)(sbb / b.passos) : 0f;
        float ppqA = a.passos / (float)a.Quadros, ppqB = b.passos / (float)b.Quadros, ppq = 0.5f * (ppqA + ppqB);
        float ca = Mediana(a.m[M_CONSULTAS]), cb = Mediana(b.m[M_CONSULTAS]);
        float dp = (fixedValido || simValido) ? pa - pb : 0f, dc = ca - cb;
        dPasso.Add(dp); dSimQ.Add(dp * ppq); dCons.Add(dc); dTot.Add(dp * ppq + dc); dTot60.Add(dp + dc); dQuadro.Add(Mediana(a.m[M_QUADRO]) - Mediana(b.m[M_QUADRO]));
        if (b.ligados != 0) semColisorLigado++; if (a.naMoldura == 0) semAcertoMoldura++;
        sb.AppendLine($"{p + 1}; {(p % 2 == 0 ? "COM,SEM" : "SEM,COM")}; {a.cenas}/{b.cenas}; {a.Quadros}/{b.Quadros}; {a.ligados}/{b.ligados}; {a.naMoldura}/{b.naMoldura}; {N(Mediana(a.m[M_QUADRO]))}/{N(Mediana(b.m[M_QUADRO]))}; {N(ppqA)}/{N(ppqB)}; {N(pa)}/{N(pb)}; {N(ca)}/{N(cb)}; {N(dp)}; {N(dp * ppq)}; {N(dc)}; {N(dp * ppq + dc)}");
        caudaQuadrosTotal += a.caudaQuadros + b.caudaQuadros;
        if (temCauda && a.caudaQuadros >= CAUDA_QUADROS_MINIMOS && b.caudaQuadros >= CAUDA_QUADROS_MINIMOS) { caudaPares++; dCauda.Add((float)(a.caudaTicks * tk / a.caudaQuadros - b.caudaTicks * tk / b.caudaQuadros)); }
      }
      sb.AppendLine();
      if (dTot.Count < PARES_MINIMOS) {   // poucos pares: os números por par ficam na tabela acima, sem resumo e SEM veredito
        sb.AppendLine($"CUSTO DAS MOLDURAS: NÃO MEDIDO — só {dTot.Count} pares válidos de {N_PARES} (mínimo {PARES_MINIMOS}): {motivo} (limite 0,3) — INCONCLUSIVO, sem veredito");
        try { if (csv.Length > 0) System.IO.File.WriteAllText(CSV, csv.ToString()); } catch { }
        try { System.IO.File.WriteAllText(SAIDA, sb.ToString()); } catch { }
        return;
      }
      sb.AppendLine(Linha("DIFERENÇA (com − sem) simulação por PASSO fixo (ms)", dPasso));
      sb.AppendLine(Linha("DIFERENÇA (com − sem) simulação por quadro, na taxa medida (ms)", dSimQ));
      sb.AppendLine(Linha("DIFERENÇA (com − sem) consultas, 400 por quadro miradas em moldura (ms)", dCons));
      sb.AppendLine(Linha("DIFERENÇA (com − sem) quadro inteiro, mediana (ms; só informativo)", dQuadro));
      sb.AppendLine(Linha("CUSTO a 60 qps (1 passo por quadro) = simulação por passo + consultas (ms/quadro)", dTot60));
      if (!temCauda) sb.AppendLine("CAUDA REAL: SEM MEDIDA — o CaudaFisica carregado não tem custoTicks/custoQuadros (só existem com o b19 --partes fita aplicado); o custo de consultas fica no pior caso das 400");
      else if (caudaPares < PARES_MINIMOS) sb.AppendLine($"CAUDA REAL: SEM MEDIDA — contador presente, mas só {caudaPares} pares tiveram >= {CAUDA_QUADROS_MINIMOS} quadros de cauda com cenário perto nas duas fases ({caudaQuadrosTotal} quadros no total): é preciso uma pipa no ar encostada em parede com janela durante a medida");
      else sb.AppendLine(Linha("CAUDA REAL (CaudaFisica.custoTicks/custoQuadros, ms por quadro com cenário perto), DIFERENÇA (com − sem)", dCauda));
      float med, lo, hi, min, max; Resumo(dTot, out med, out lo, out hi, out min, out max); float meia = (hi - lo) * 0.5f;
      string ressalva = "";
      if (!completa) ressalva += " | MEDIÇÃO INCOMPLETA (" + motivo + ")";
      if (!fixedValido && !simValido) ressalva += " | SEM MARCADOR DE SIMULAÇÃO VÁLIDO (só consultas)";
      if (semAcertoMoldura > 0) ressalva += " | em " + semAcertoMoldura + " par(es) nenhum raio acertou moldura na fase COM";
      if (semColisorLigado > 0) ressalva += " | em " + semColisorLigado + " par(es) a fase SEM ainda tinha colisor ligado";
      if (Time.timeScale == 0f) ressalva += " | timeScale 0 (jogo pausado: a simulação não rodou)";
      bool conclusivo = completa && dTot.Count >= PARES_MINIMOS && meia < MEIA_LARGURA_MAX_MS && (fixedValido || simValido) && semColisorLigado == 0 && semAcertoMoldura == 0 && Time.timeScale != 0f;
      string lado = hi <= LIMITE_MS ? "intervalo inteiro DENTRO do limite" : lo > LIMITE_MS ? "intervalo inteiro ACIMA do limite: trocar por caixa" : "o intervalo CRUZA o limite";
      sb.AppendLine($"CUSTO DAS MOLDURAS: {N(med)} ms/quadro ± {N(meia)} (limite 0,3) — {(conclusivo ? "CONCLUSIVO" : "INCONCLUSIVO")} — {lado}: intervalo [{N(lo)}; {N(hi)}], mín {N(min)}, máx {N(max)}, {dTot.Count} pares válidos de {N_PARES} ({descartados} descartados); = simulação {N(Mediana(dSimQ))} + consultas {N(Mediana(dCons))} (medianas); {ligadosInicio} molduras ligadas na Vila{ressalva}");
    } else {
      sb.AppendLine($"CUSTO DAS MOLDURAS: NÃO MEDIDO — 0 pares válidos de {N_PARES}: {motivo} (limite 0,3) — INCONCLUSIVO, sem veredito");
    }
    try { if (csv.Length > 0) System.IO.File.WriteAllText(CSV, csv.ToString()); } catch { }
    try { System.IO.File.WriteAllText(SAIDA, sb.ToString()); } catch { }
  }

  /// <summary>Alguém tirou o editor do Play: guarda a pilha (quem pediu aparece nela quando o pedido é síncrono) e marca o Editor.log.</summary>
  static void AoMudarPlay(PlayModeStateChange e) {
    if (e != PlayModeStateChange.ExitingPlayMode) return;
    try { pilhaSaida = System.Environment.StackTrace; } catch { pilhaSaida = "(sem pilha)"; }
    Debug.Log("[T26 b30] ExitingPlayMode no meio da medição do custo das molduras (este script nunca pede saída do Play). Pilha:\n" + pilhaSaida);
    Fim("saiu do Play no meio da medição (evento ExitingPlayMode aos " + N(EditorApplication.timeSinceStartup - t0) + " s; este script não pede saída do Play)", false);
  }
  static void AoRecarregar() { Fim("scripts recarregados no meio da medição", false); }

  static void Tick() {
    try { Passo(); } catch (System.Exception ex) { Fim("ERRO: " + ex.GetType().Name + ": " + ex.Message, false); }
  }

  /// <summary>Conferência dos primeiros segundos falhou: não mede nada e escreve o motivo.</summary>
  static void Abortar(string motivo) { conferenciaTxt = "ABORTADA — " + motivo; Fim("ABORTADA NA CONFERÊNCIA: " + motivo, false); }

  /// <summary>Cabe mais um par inteiro antes do tempo máximo?</summary>
  static bool CabeUmPar(double agora) => agora - t0 + 2.0 * (ASSENTA_S + FASE_S) + FOLGA_FIM_S <= TEMPO_MAXIMO_S;

  static void Passo() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play no meio da medição (EditorApplication.isPlaying=false visto no update, sem evento ExitingPlayMode antes)", false); return; }
    double agora = EditorApplication.timeSinceStartup;
    if (agora - t0 > TEMPO_MAXIMO_S) { Fim("TEMPO MÁXIMO de " + N(TEMPO_MAXIMO_S) + " s (jogo pausado ou editor lento) " + (emEspera ? "na espera dos setores" : "no par " + (par + 1)), false); return; }
    if (emEspera) {   // espera dos setores: assinatura e nº de molduras ligadas iguais por ESTAVEL_S (ou acaba o prazo)
      if (Time.frameCount != confQuadroVisto) {   // conferência: os marcadores do Profiler estão dando amostra?
        confQuadroVisto = Time.frameCount; confQuadros++;
        if (rec[R_FIXED].Valid && rec[R_FIXED].LastValue > 0) confFixed++;
        if (rec[R_SIM].Valid && rec[R_SIM].LastValue > 0) confSim++;
      }
      if (agora < proxima) return; proxima = agora + ESPERA_PASSO_S;
      string a = Assinatura(); if (a != assinAnterior) { assinAnterior = a; tEstavel = agora; Coletar(); }
      int sum; int n = Ligados(out sum); if (n != nAnterior || sum > 0) { nAnterior = n; tEstavel = agora; if (sum > 0) Coletar(); }
      bool estavel = n > 0 && agora - tEstavel >= ESTAVEL_S;
      if (!estavel && agora - t0 < ESPERA_MAX_S) return;
      if (!estavel) { Abortar($"os setores não ficaram {N(ESTAVEL_S)} s parados em {N(ESPERA_MAX_S)} s de espera (molduras ligadas {n}; {a})"); return; }
      notas.AppendLine($"setores parados por {N(agora - tEstavel)} s antes de medir ({a}; molduras ligadas {n}; fila de carga {PipaVerse.FilaCarga.Pendentes})");
      var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
      posTxt = (j != null ? "" : "(SEM Jogador.Atual: usei a câmera) ") + "(" + N(pj.x) + "," + N(pj.y) + "," + N(pj.z) + ")";
      ligadosInicio = n;
      if (n == 0 || !Preparar(pj)) { Abortar($"nenhuma moldura com colisor ligado nas cenas carregadas (guarnições {guarn}, MeshCollider nossos {nossos.Count})"); return; }
      if (n != nossos.Count) { Abortar($"molduras ligadas {n} diferente do esperado {nossos.Count} (todas as carregadas com MeshCollider nosso)"); return; }
      if (Time.timeScale == 0f) { Abortar("timeScale 0: jogo pausado, a simulação não roda"); return; }
      if (confQuadros < 10) { Abortar($"só {confQuadros} quadros do jogo em {N(agora - t0)} s de espera (editor parado ou sem foco)"); return; }
      if (confFixed == 0 && confSim == 0) { Abortar($"os marcadores do Profiler não deram amostra em {confQuadros} quadros (FixedUpdate.PhysicsFixedUpdate válido {rec[R_FIXED].Valid}, Physics.Simulate válido {rec[R_SIM].Valid})"); return; }
      int naMold = 0; RaycastHit hc;
      for (int k = 0; k < N_RAIOS; k++) if (Physics.Raycast(rO[k], rD[k], out hc, DIST_RAIO + FOLGA_RAIO, mascara, QueryTriggerInteraction.Ignore) && conjunto.Contains(hc.collider)) naMold++;
      if (naMold == 0) { Abortar("nenhum dos 200 raios tem moldura como 1º acerto: as consultas não tocam as molduras"); return; }
      PausarStreaming();
      if (pausouStreaming && streaming != null && streaming.enabled) { Abortar("pedi a pausa do StreamingSetores e ele continuou ligado"); return; }
      conferenciaTxt = $"OK aos {N(agora - t0)} s — molduras ligadas {n} = esperado {nossos.Count}; setores parados {N(agora - tEstavel)} s; marcadores com amostra em {confFixed} (FixedUpdate.PhysicsFixedUpdate) e {confSim} (Physics.Simulate) de {confQuadros} quadros; {naMold} de {N_RAIOS} raios acertam moldura primeiro; streaming: {(pausouStreaming ? "pausado de fato (enabled=False)" : "não pausado")}";
      float x, y; int c, d; Consultas(out x, out y, out c, out d);   // aquece o código das consultas fora da medida
      emEspera = false; ultimoQuadro = Time.frameCount; IniciarFase(0, 0); return;
    }
    if (Time.frameCount == ultimoQuadro) return; ultimoQuadro = Time.frameCount;   // um registro por quadro do JOGO
    double t = agora - tFase; if (t < ASSENTA_S) return;
    if (!contouFase) { contouFase = true; ContarFase(); return; }
    float fx = Time.fixedTime; int passos = Mathf.Max(0, Mathf.RoundToInt((fx - ultimoFixed) / Mathf.Max(1e-5f, Time.fixedDeltaTime))); ultimoFixed = fx;
    amostra[M_QUADRO] = Time.unscaledDeltaTime * 1000f;
    amostra[M_SIM] = rec[R_SIM].Valid ? rec[R_SIM].LastValue / 1e6f : 0f; amostra[M_FIXED] = rec[R_FIXED].Valid ? rec[R_FIXED].LastValue / 1e6f : 0f;   // ns -> ms
    int ac, to; Consultas(out amostra[M_RAIO], out amostra[M_ESFERA], out ac, out to); amostra[M_CONSULTAS] = amostra[M_RAIO] + amostra[M_ESFERA];
    bool com = ComColisor(par, pos);
    atual.passos += passos; atual.somaSim += amostra[M_SIM]; atual.somaFixed += amostra[M_FIXED];
    atual.csv.Append(par + 1).Append(';').Append(pos + 1).Append(';').Append(com ? "COM" : "SEM").Append(';').Append(Time.frameCount).Append(';').Append(N(amostra[M_QUADRO])).Append(';').Append(passos);
    for (int m = 0; m < NM; m++) { atual.m[m].Add(amostra[m]); if (m > M_QUADRO) atual.csv.Append(';').Append(N(amostra[m])); }
    atual.csv.Append('\n');
    if (t < ASSENTA_S + FASE_S) return;
    // fim da fase: contadores da cauda e conferência do streaming
    long ct; int cq, cc; if (LerCauda(out ct, out cq, out cc)) { atual.caudaTicks = ct - caudaT0; atual.caudaQuadros = cq - caudaQ0; atual.caudaConsultas = cc - caudaC0; }
    int sumiu; Ligados(out sumiu);
    if (Assinatura() != atual.assinatura || sumiu > 0) {   // entrou ou saiu cena no meio da fase: o par não vale
      descartados++; notas.AppendLine($"par {par + 1} DESCARTADO na {pos + 1}ª fase: os setores mudaram ({atual.assinatura} -> {Assinatura()}; colisores destruídos {sumiu})");
      Religar(); Coletar(); pares[par][0] = null; pares[par][1] = null;
      if (!CabeUmPar(agora)) { Fim("sem tempo para repetir o par descartado", false); return; }
      IniciarFase(par, 0); return;
    }
    if (pos == 0) { IniciarFase(par, 1); return; }
    paresOk = par + 1;
    if (paresOk == N_PARES) { Fim("medição completa", true); return; }
    if (!CabeUmPar(agora)) { Fim($"medição completa com {paresOk} pares (não coube o {paresOk + 1}º em {N(TEMPO_MAXIMO_S)} s)", paresOk >= PARES_MINIMOS); return; }
    IniciarFase(par + 1, 0);
  }

  /// <summary>Medição de outra chamada ainda correndo? (cada chamada do rs.sh é um assembly novo: o arquivo é o único estado comum.)</summary>
  static bool EmAndamento() {
    try {
      if (!System.IO.File.Exists(SAIDA)) return false;
      if ((System.DateTime.Now - System.IO.File.GetLastWriteTime(SAIDA)).TotalSeconds > TEMPO_MAXIMO_S + 8.0) return false;
      using (var r = new System.IO.StreamReader(SAIDA)) { var l = r.ReadLine(); return l != null && l.StartsWith("EM ANDAMENTO"); }
    } catch { return false; }
  }

  /// <summary>Ponto de entrada do rs.sh: arma a medição (3 a 8 s de espera dos setores + até 8 pares de 5,5 s; teto 50 s) e volta na hora.</summary>
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play — ligar o Play e ir a Vila antes";
    if (armado || EmAndamento()) return "RECUSADO: medicao em andamento (esperar a linha CUSTO DAS MOLDURAS em molduras_custo2.txt)";
    try {
      mascara = PipaVerse.Tri.MascaraCenario;
      desligados.Clear(); terminou = false; emEspera = true; nAnterior = -1; contouFase = false; religadosAntes = 0; alvosTxt = ""; posTxt = ""; streamingTxt = "não chegou à decisão de pausar";
      conferenciaTxt = ""; pilhaSaida = ""; confQuadros = confFixed = confSim = 0; confQuadroVisto = -1;
      par = 0; pos = 0; paresOk = 0; descartados = 0; pausouStreaming = false; streaming = null; atual = null;
      pares = new Fase[N_PARES][]; for (int p = 0; p < N_PARES; p++) pares[p] = new Fase[2];
      var tc = typeof(PipaVerse.CaudaFisica); var fl = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
      cTicks = tc.GetField("custoTicks", fl); cQuadros = tc.GetField("custoQuadros", fl); cConsultas = tc.GetField("custoConsultas", fl);
      Coletar(); assinAnterior = Assinatura();
      foreach (var mc in nossos) if (mc != null && !mc.enabled) { mc.enabled = true; religadosAntes++; }   // sobra de chamada anterior que não fechou
      notas = new System.Text.StringBuilder();
      rec = new ProfilerRecorder[MARCAS.Length];
      for (int i = 0; i < MARCAS.Length; i++) rec[i] = ProfilerRecorder.StartNew(ProfilerCategory.Physics, MARCAS[i]);
      System.IO.File.WriteAllText(SAIDA, $"EM ANDAMENTO desde {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} (pronto quando houver a linha CUSTO DAS MOLDURAS)" + System.Environment.NewLine);
      t0 = EditorApplication.timeSinceStartup; proxima = t0; tEstavel = t0;
      EditorApplication.update += Tick; EditorApplication.playModeStateChanged += AoMudarPlay; AssemblyReloadEvents.beforeAssemblyReload += AoRecarregar; armado = true;
      int sum; return $"INICIADA_OK guarnicoes={guarn} colisores_nossos={nossos.Count} ligados={Ligados(out sum)} religados_de_antes={religadosAntes} cenas={SceneManager.sceneCount} contador_cauda={(cTicks != null && cQuadros != null)} saida=b30_custo/molduras_custo2.txt";
    } catch (System.Exception ex) {
      try { Religar(); RestaurarStreaming(); Soltar(); } catch { }
      return "ERRO ao armar: " + ex.GetType().Name + " " + ex.Message;
    }
  }
}

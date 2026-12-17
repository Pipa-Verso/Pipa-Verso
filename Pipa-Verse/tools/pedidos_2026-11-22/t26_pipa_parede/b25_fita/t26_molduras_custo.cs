// 25/11/2026 (T26 b25) — CUSTO DE FÍSICA DAS MOLDURAS DE JANELA (os 454 MeshCollider LOD2 postos em 25/11 00:01 nas Guarnicao_*_janela).
// Rodar COM o Play ligado, jogador PARADO na Vila (não teleporta, não cria nem destrói objeto, não grava cena nem save):
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b25_fita/t26_molduras_custo.cs" 60
// Volta na hora ("INICIADA_OK ..."); o trabalho corre em EditorApplication.update e o resultado sai em b25_fita/molduras_custo.txt
// (1ª linha "EM ANDAMENTO" enquanto mede; pronto = tem a linha "CUSTO DAS MOLDURAS: ...") e b25_fita/molduras_custo_quadros.csv.
// O QUE MEDE: 4 fases alternadas de 5 s — A1 (COM colisor) / B1 (SEM) / A2 (COM) / B2 (SEM) — com 0,4 s de assentamento no começo de cada
//   uma (fora da medida). Antes espera os setores (até 6 s: a contagem de molduras tem de repetir em duas leituras seguidas).
//   Por quadro do jogo: ms de quadro (Time.unscaledDeltaTime); ProfilerRecorder (ProfilerCategory.Physics) de "Physics.Simulate",
//   "Physics.Processing", "Physics.FetchResults" e "FixedUpdate.PhysicsFixedUpdate" (valor do último quadro fechado, soma das amostras do
//   quadro); e, com Stopwatch, 200 Physics.Raycast + 200 Physics.CheckSphere em pontos FIXOS em volta das 3 molduras mais próximas do
//   jogador (máscara Tri.MascaraCenario, a da pipa) — a medida que importa para a pipa: é o pior caso, toda consulta mira uma moldura.
// SEM colisor = enabled=false nos MeshCollider NOSSOS das cenas carregadas (mesma identificação do b20/t26_guarnicoes_colisor_contar.cs:
//   objeto do MeshFilter do filho LOD2 da guarnição; sem LOD2, o do LOD0). Nada é removido.
// RESTAURA SEMPRE (enabled=true só nos que ESTE script desligou): no fim, em erro, no tempo máximo (32 s), ao sair do Play e antes de
//   recarregar os scripts. Se uma chamada anterior deixou algum desligado, a chamada seguinte religa antes de medir. O que não dá para
//   restaurar daqui (editor travado) some ao sair do Play: é estado de Play, nenhuma cena é salva. Reserva: t26_molduras_religar.cs.
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using Unity.Profiling; using System.Collections.Generic; using System.Globalization;
public static class Script {
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b25_fita/";
  const string SAIDA = PASTA + "molduras_custo.txt", CSV = PASTA + "molduras_custo_quadros.csv";
  const double FASE_S = 5.0, ASSENTA_S = 0.4, ESPERA_MAX_S = 6.0, ESPERA_PASSO_S = 1.0, TEMPO_MAXIMO_S = 32.0;
  const int N_RAIOS = 200, N_ESFERAS = 200, N_ALVOS = 3, N_FASES = 4, QUADROS_MINIMOS = 30;
  const float LIMITE_MS = 0.3f, RAIO_ESFERA = 0.05f, DIST_RAIO = 2.0f, FOLGA_RAIO = 0.5f;
  static readonly string[] MARCAS = { "Physics.Simulate", "Physics.Processing", "Physics.FetchResults", "FixedUpdate.PhysicsFixedUpdate" };
  static readonly string[] MEDIDAS = { "quadro", "Physics.Simulate", "Physics.Processing", "Physics.FetchResults", "FixedUpdate.PhysicsFixedUpdate", "200 Raycast", "200 CheckSphere", "consultas (400)" };
  const int M_QUADRO = 0, M_MARCA0 = 1, M_FIXED = 4, M_RAIO = 5, M_ESFERA = 6, M_CONSULTAS = 7, NM = 8;
  static readonly string[] ROTULO = { "A1", "B1", "A2", "B2" };

  static readonly List<MeshCollider> nossos = new List<MeshCollider>(), desligados = new List<MeshCollider>();
  static readonly HashSet<Collider> conjunto = new HashSet<Collider>();
  static readonly Vector3[] rO = new Vector3[N_RAIOS], rD = new Vector3[N_RAIOS], eC = new Vector3[N_ESFERAS];
  static List<float>[][] dados; static ProfilerRecorder[] rec; static readonly float[] amostra = new float[NM];
  static System.Text.StringBuilder csv, notas;
  static double t0, tFase, proxima; static int fase, ultimoQuadro, nAnterior, cenasAnterior, mascara;
  static bool contouFase, armado, terminou;
  static int guarn, outros, malhaIgual, ligadosInicio, religadosAntes;
  static readonly int[] fLigados = new int[N_FASES], fCenas = new int[N_FASES], fDesligou = new int[N_FASES], fAcertos = new int[N_FASES], fNaMoldura = new int[N_FASES], fEsferas = new int[N_FASES], fSumiram = new int[N_FASES];
  static string alvosTxt = "", posTxt = "";

  static string N(double v) => v.ToString("0.000", CultureInfo.InvariantCulture);
  static bool ComColisor(int f) => f % 2 == 0;

  /// <summary>O objeto em que o _aplicar pôs o colisor: o do MeshFilter do filho LOD2; sem LOD2 (ou sem malha), o do LOD0; senão o 1º da guarnição.</summary>
  static MeshFilter FiltroDoAplicar(Transform g) {
    var l2 = g.Find("LOD2"); var mf = l2 != null ? l2.GetComponent<MeshFilter>() : null;
    if (mf != null && mf.sharedMesh != null) return mf;
    var l0 = g.Find("LOD0"); return l0 != null ? l0.GetComponent<MeshFilter>() : g.GetComponentInChildren<MeshFilter>(true);
  }

  /// <summary>Lê as cenas CARREGADAS: guarnições de janela, os MeshCollider nossos (em <c>nossos</c>) e os outros colisores dentro delas.
  /// No Play a malha do MeshFilter pode ser a do lote estático, por isso o critério é o OBJETO; a igualdade de malha só é contada.</summary>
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
  }

  /// <summary>Quantos dos nossos estão valendo para a física (componente ligado e objeto ativo); <paramref name="sumiram"/> = destruídos (setor descarregado).</summary>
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

  /// <summary>Direção k de n numa esfera (espiral áurea): pontos fixos, iguais em toda fase.</summary>
  static Vector3 Espiral(int k, int n) {
    float y = 1f - 2f * (k + 0.5f) / n, r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)), a = k * 2.3999632f;
    return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
  }

  /// <summary>Triângulos da malha do colisor, sem ler os índices (funciona com malha não legível).</summary>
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
    conjunto.Clear(); foreach (var mc in nossos) if (mc != null) conjunto.Add(mc);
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

  static void IniciarFase(int f) {
    fase = f; tFase = EditorApplication.timeSinceStartup; contouFase = false;
    if (ComColisor(f)) Religar(); else fDesligou[f] = Desligar();
  }

  /// <summary>Uma vez por fase, depois do assentamento e fora da medida: colisores ligados, cenas e o que as consultas acertam (prova de que o estado mudou).</summary>
  static void ContarFase() {
    fLigados[fase] = Ligados(out fSumiram[fase]); fCenas[fase] = SceneManager.sceneCount;
    int ac = 0, mo = 0, es = 0; RaycastHit h;
    for (int k = 0; k < N_RAIOS; k++) if (Physics.Raycast(rO[k], rD[k], out h, DIST_RAIO + FOLGA_RAIO, mascara, QueryTriggerInteraction.Ignore)) { ac++; if (conjunto.Contains(h.collider)) mo++; }
    for (int k = 0; k < N_ESFERAS; k++) if (Physics.CheckSphere(eC[k], RAIO_ESFERA, mascara, QueryTriggerInteraction.Ignore)) es++;
    fAcertos[fase] = ac; fNaMoldura[fase] = mo; fEsferas[fase] = es;
  }

  static void Est(List<float> v, out float media, out float p95, out float pior) {
    media = p95 = pior = 0f; if (v.Count == 0) return;
    var o = new List<float>(v); o.Sort(); double s = 0; foreach (var x in o) s += x;
    media = (float)(s / o.Count); pior = o[o.Count - 1]; p95 = o[Mathf.Clamp(Mathf.CeilToInt(0.95f * o.Count) - 1, 0, o.Count - 1)];
  }

  static List<float> Juntar(int m, int f1, int f2) { var l = new List<float>(dados[f1][m]); l.AddRange(dados[f2][m]); return l; }

  static void Soltar() {
    EditorApplication.update -= Tick; EditorApplication.playModeStateChanged -= AoMudarPlay; AssemblyReloadEvents.beforeAssemblyReload -= AoRecarregar; armado = false;
    if (rec != null) foreach (var r in rec) if (r.Valid) r.Dispose();
  }

  /// <summary>Fecha a medição por QUALQUER caminho: religa, solta os ganchos e grava o relatório (sempre com a linha "CUSTO DAS MOLDURAS").</summary>
  static void Fim(string motivo, bool completa) {
    if (terminou) return; terminou = true;
    int religados = 0, ligadosFim = -1, sumiramFim = 0; string erroFim = "";
    try { religados = Religar(); ligadosFim = Ligados(out sumiramFim); } catch (System.Exception ex) { erroFim = " | ERRO AO RELIGAR: " + ex.Message; }
    var validas = new bool[MARCAS.Length];
    if (rec != null) for (int i = 0; i < MARCAS.Length; i++) validas[i] = rec[i].Valid;
    Soltar();
    var sb = new System.Text.StringBuilder();
    sb.AppendLine($"T26 b25 — CUSTO DE FÍSICA DAS MOLDURAS DE JANELA (MeshCollider LOD2) — {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} — {motivo}{erroFim}");
    sb.AppendLine($"jogador {posTxt}; cenas carregadas no fim {SceneManager.sceneCount}; Physics.simulationMode {Physics.simulationMode}; fixedDeltaTime {N(Time.fixedDeltaTime)} s; timeScale {N(Time.timeScale)}; fases de {N(FASE_S)} s (+{N(ASSENTA_S)} s de assentamento fora da medida)");
    sb.AppendLine($"MOLDURAS: guarnições de janela carregadas {guarn}; com MeshCollider nosso {nossos.Count} (malha igual à do filtro em {malhaIgual}); ligados no início {ligadosInicio}; DESLIGADAS na fase B1 {fDesligou[1]}, na B2 {fDesligou[3]}; religadas no fim {religados}; ligados depois de restaurar {ligadosFim} (destruídos por descarga de setor {sumiramFim}); outros colisores dentro das guarnições (não tocados) {outros}; religados de uma chamada anterior {religadosAntes}");
    sb.AppendLine($"RESTAURADO: {(ligadosFim >= 0 && ligadosFim + sumiramFim >= ligadosInicio ? "sim" : "CONFERIR")} (ligados {ligadosFim} + destruídos {sumiramFim} x {ligadosInicio} no início)");
    sb.AppendLine($"CONSULTAS por quadro: {N_RAIOS} Physics.Raycast ({N(DIST_RAIO + FOLGA_RAIO)} m, de {N(DIST_RAIO)} m de fora para o centro) + {N_ESFERAS} Physics.CheckSphere (raio {N(RAIO_ESFERA)} m), máscara Tri.MascaraCenario, pontos fixos em volta de: {alvosTxt}");
    if (notas != null && notas.Length > 0) sb.Append(notas);
    bool temDados = dados != null && dados[0][M_QUADRO].Count > 0 && dados[1][M_QUADRO].Count > 0;
    if (temDados) {
      sb.AppendLine(); sb.AppendLine("fase; estado; quadros; colisores ligados; destruídos; cenas; raios que acertam (de 200); raios cujo 1º acerto é moldura; esferas que tocam (de 200)");
      for (int f = 0; f < N_FASES; f++) sb.AppendLine($"{ROTULO[f]}; {(ComColisor(f) ? "COM" : "SEM")}; {dados[f][M_QUADRO].Count}; {fLigados[f]}; {fSumiram[f]}; {fCenas[f]}; {fAcertos[f]}; {fNaMoldura[f]}; {fEsferas[f]}");
      sb.AppendLine(); sb.AppendLine("medida (ms por quadro); fase; média; p95; pior");
      var dif = new float[NM]; var difP95 = new float[NM]; var ruido = new float[NM];
      for (int m = 0; m < NM; m++) {
        bool marca = m >= M_MARCA0 && m < M_MARCA0 + MARCAS.Length;
        if (marca && !validas[m - M_MARCA0]) { sb.AppendLine($"{MEDIDAS[m]}; MARCADOR INVÁLIDO neste editor (sem medida)"); continue; }
        float me, p, pi; var medias = new float[N_FASES];
        for (int f = 0; f < N_FASES; f++) { Est(dados[f][m], out me, out p, out pi); medias[f] = me; sb.AppendLine($"{MEDIDAS[m]}; {ROTULO[f]} {(ComColisor(f) ? "COM" : "SEM")}; {N(me)}; {N(p)}; {N(pi)}"); }
        float ma, pa, xa, mb, pb, xb; Est(Juntar(m, 0, 2), out ma, out pa, out xa); Est(Juntar(m, 1, 3), out mb, out pb, out xb);
        sb.AppendLine($"{MEDIDAS[m]}; COM (A1+A2); {N(ma)}; {N(pa)}; {N(xa)}"); sb.AppendLine($"{MEDIDAS[m]}; SEM (B1+B2); {N(mb)}; {N(pb)}; {N(xb)}");
        dif[m] = ma - mb; difP95[m] = pa - pb; ruido[m] = Mathf.Max(Mathf.Abs(medias[0] - medias[2]), Mathf.Abs(medias[1] - medias[3]));
        if (marca && xa == 0f && xb == 0f) sb.AppendLine($"{MEDIDAS[m]}; ATENÇÃO: sempre 0 — o marcador não teve amostra (nome diferente nesta versão, ou a física não rodou)");
      }
      sb.AppendLine();
      for (int m = 0; m < NM; m++) {
        if (m >= M_MARCA0 && m < M_MARCA0 + MARCAS.Length && !validas[m - M_MARCA0]) continue;
        sb.AppendLine($"DIFERENÇA (com − sem) {MEDIDAS[m]}: média {N(dif[m])} ms/quadro; p95 {N(difP95[m])}; ruído entre repetições (A1−A2, B1−B2) {N(ruido[m])}{(Mathf.Abs(dif[m]) <= ruido[m] ? " — DENTRO DO RUÍDO" : "")}");
      }
      int mSim = validas[M_FIXED - M_MARCA0] ? M_FIXED : M_MARCA0;   // simulação: o passo fixo inteiro; sem ele, o Physics.Simulate
      bool simValida = validas[mSim - M_MARCA0];
      float custo = (simValida ? dif[mSim] : 0f) + dif[M_CONSULTAS], ru = (simValida ? ruido[mSim] : 0f) + ruido[M_CONSULTAS];
      int menor = int.MaxValue; for (int f = 0; f < N_FASES; f++) menor = Mathf.Min(menor, dados[f][M_QUADRO].Count);
      string ressalva = "";
      if (!completa) ressalva += " | MEDIÇÃO INCOMPLETA (" + motivo + ")";
      if (menor < QUADROS_MINIMOS) ressalva += " | POUCOS QUADROS (menor fase " + menor + ")";
      if (fNaMoldura[0] == 0) ressalva += " | NENHUM raio acertou moldura na fase A1 (as consultas não tocam as molduras: medida das consultas não vale)";
      if (fLigados[1] != 0 || fLigados[3] != 0) ressalva += " | fase SEM ainda tinha colisor ligado (B1 " + fLigados[1] + ", B2 " + fLigados[3] + ")";
      if (fCenas[0] != fCenas[1] || fCenas[1] != fCenas[2] || fCenas[2] != fCenas[3]) ressalva += " | o número de cenas mudou entre as fases (streaming): comparar com cuidado";
      if (Time.timeScale == 0f) ressalva += " | timeScale 0 (jogo pausado: a simulação não rodou)";
      sb.AppendLine($"CUSTO DAS MOLDURAS: {N(custo)} ms/quadro (limite 0,3) — {(custo <= LIMITE_MS ? "DENTRO do limite" : "ACIMA do limite: trocar por caixa")} = simulação ({(simValida ? MEDIDAS[mSim] : "sem marcador válido")}) {N(simValida ? dif[mSim] : 0f)} + consultas (400 por quadro, todas miradas em moldura) {N(dif[M_CONSULTAS])}; ruído {N(ru)}; {ligadosInicio} molduras ligadas na Vila, {fDesligou[1]} desligadas na fase SEM{ressalva}");
    } else {
      sb.AppendLine($"CUSTO DAS MOLDURAS: NÃO MEDIDO ({motivo}) (limite 0,3)");
    }
    try { if (csv != null && csv.Length > 0) System.IO.File.WriteAllText(CSV, csv.ToString()); } catch { }
    try { System.IO.File.WriteAllText(SAIDA, sb.ToString()); } catch { }
  }

  static void AoMudarPlay(PlayModeStateChange e) { if (e == PlayModeStateChange.ExitingPlayMode) Fim("saiu do Play no meio da medição", false); }
  static void AoRecarregar() { Fim("scripts recarregados no meio da medição", false); }

  static void Tick() {
    try { Passo(); } catch (System.Exception ex) { Fim("ERRO: " + ex.GetType().Name + ": " + ex.Message, false); }
  }

  static void Passo() {
    if (!EditorApplication.isPlaying) { Fim("saiu do Play no meio da medição", false); return; }
    double agora = EditorApplication.timeSinceStartup;
    if (agora - t0 > TEMPO_MAXIMO_S) { Fim("TEMPO MÁXIMO de " + N(TEMPO_MAXIMO_S) + " s (jogo pausado ou editor lento) na fase " + (fase < 0 ? "de espera" : ROTULO[fase]), false); return; }
    if (fase < 0) {   // espera dos setores: a contagem tem de repetir em duas leituras seguidas (ou acaba o prazo)
      if (agora < proxima) return; proxima = agora + ESPERA_PASSO_S;
      Coletar(); int sum; int n = Ligados(out sum); int cenas = SceneManager.sceneCount;
      bool estavel = n > 0 && n == nAnterior && cenas == cenasAnterior; nAnterior = n; cenasAnterior = cenas;
      if (!estavel && agora - t0 < ESPERA_MAX_S) return;
      if (!estavel) notas.AppendLine($"ATENÇÃO: os setores não assentaram em {N(ESPERA_MAX_S)} s (molduras ligadas {n}, cenas {cenas}); medi assim mesmo");
      var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
      posTxt = (j != null ? "" : "(SEM Jogador.Atual: usei a câmera) ") + "(" + N(pj.x) + "," + N(pj.y) + "," + N(pj.z) + ")";
      ligadosInicio = n;
      if (n == 0 || !Preparar(pj)) { Fim($"nenhuma moldura com colisor ligado nas cenas carregadas (guarnições {guarn}, MeshCollider nossos {nossos.Count})", false); return; }
      float a, b; int c, d; Consultas(out a, out b, out c, out d);   // aquece o código das consultas fora da medida
      ultimoQuadro = Time.frameCount; IniciarFase(0); return;
    }
    if (Time.frameCount == ultimoQuadro) return; ultimoQuadro = Time.frameCount;   // um registro por quadro do JOGO
    double t = agora - tFase; if (t < ASSENTA_S) return;
    if (!contouFase) { contouFase = true; ContarFase(); return; }
    amostra[M_QUADRO] = Time.unscaledDeltaTime * 1000f;
    for (int i = 0; i < MARCAS.Length; i++) amostra[M_MARCA0 + i] = rec[i].Valid ? rec[i].LastValue / 1e6f : 0f;   // ns -> ms
    int ac, to; Consultas(out amostra[M_RAIO], out amostra[M_ESFERA], out ac, out to); amostra[M_CONSULTAS] = amostra[M_RAIO] + amostra[M_ESFERA];
    csv.Append(ROTULO[fase]).Append(';').Append(ComColisor(fase) ? "COM" : "SEM").Append(';').Append(Time.frameCount);
    for (int m = 0; m < NM; m++) { dados[fase][m].Add(amostra[m]); csv.Append(';').Append(N(amostra[m])); }
    csv.Append(';').Append(ac).Append(';').Append(to).Append('\n');
    if (t >= ASSENTA_S + FASE_S) { if (fase == N_FASES - 1) Fim("medição completa", true); else IniciarFase(fase + 1); }
  }

  /// <summary>Medição de outra chamada ainda correndo? (cada chamada do rs.sh é um assembly novo: o arquivo é o único estado comum.)</summary>
  static bool EmAndamento() {
    try {
      if (!System.IO.File.Exists(SAIDA)) return false;
      if ((System.DateTime.Now - System.IO.File.GetLastWriteTime(SAIDA)).TotalSeconds > TEMPO_MAXIMO_S + 8.0) return false;
      using (var r = new System.IO.StreamReader(SAIDA)) { var l = r.ReadLine(); return l != null && l.StartsWith("EM ANDAMENTO"); }
    } catch { return false; }
  }

  /// <summary>Ponto de entrada do rs.sh: arma a medição (cerca de 22 s, mais até 6 s de espera dos setores) e volta na hora.</summary>
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play — ligar o Play e ir a Vila antes";
    if (armado || EmAndamento()) return "RECUSADO: medicao em andamento (esperar a linha CUSTO DAS MOLDURAS em molduras_custo.txt)";
    try {
      mascara = PipaVerse.Tri.MascaraCenario;
      desligados.Clear(); terminou = false; fase = -1; nAnterior = -1; cenasAnterior = -1; contouFase = false; religadosAntes = 0; alvosTxt = ""; posTxt = "";
      for (int f = 0; f < N_FASES; f++) { fLigados[f] = fCenas[f] = fDesligou[f] = fAcertos[f] = fNaMoldura[f] = fEsferas[f] = fSumiram[f] = 0; }
      Coletar();
      foreach (var mc in nossos) if (mc != null && !mc.enabled) { mc.enabled = true; religadosAntes++; }   // sobra de chamada anterior que não fechou
      dados = new List<float>[N_FASES][];
      for (int f = 0; f < N_FASES; f++) { dados[f] = new List<float>[NM]; for (int m = 0; m < NM; m++) dados[f][m] = new List<float>(1024); }
      csv = new System.Text.StringBuilder(1 << 16); notas = new System.Text.StringBuilder();
      csv.Append("fase;estado;quadro"); foreach (var m in MEDIDAS) csv.Append(';').Append(m).Append(" ms"); csv.Append(";raios que acertam;esferas que tocam\n");
      rec = new ProfilerRecorder[MARCAS.Length];
      for (int i = 0; i < MARCAS.Length; i++) rec[i] = ProfilerRecorder.StartNew(ProfilerCategory.Physics, MARCAS[i]);
      System.IO.File.WriteAllText(SAIDA, $"EM ANDAMENTO desde {System.DateTime.Now:dd/MM/yyyy HH:mm:ss} (pronto quando houver a linha CUSTO DAS MOLDURAS)" + System.Environment.NewLine);
      t0 = EditorApplication.timeSinceStartup; proxima = t0;
      EditorApplication.update += Tick; EditorApplication.playModeStateChanged += AoMudarPlay; AssemblyReloadEvents.beforeAssemblyReload += AoRecarregar; armado = true;
      int sum; return $"INICIADA_OK guarnicoes={guarn} colisores_nossos={nossos.Count} ligados={Ligados(out sum)} religados_de_antes={religadosAntes} cenas={SceneManager.sceneCount} saida=b25_fita/molduras_custo.txt";
    } catch (System.Exception ex) {
      try { Religar(); Soltar(); } catch { }
      return "ERRO ao armar: " + ex.GetType().Name + " " + ex.Message;
    }
  }
}

// 25/11/2026 T26 b27 — VARIANTE "TOPO INTEIRO" (gerado por b27_escada_topo/montar_topo.py a partir de b26_escada/t26_escada_colisor.cs):
// caixas até LAJE - 0,05 (o b26 parava em laje - 0,60) + componente PipaVerse.Mundo.IgnorarJogador em cada caixa. Exige o
// IgnorarJogador.cs em Assets (aplicar_ignorar.py). Saídas em rodada_b27_resultados/. NÃO É O DESENHO APROVADO: pronta, separada.
// 25/11/2026 (T26 b26_escada) — COLISOR ATRÁS DAS LATERAIS DAS ESCADAS DE MÃO DESENHADAS (Casa_<grupo>_EscadaMao_<id>, cenas Perto_*).
// Refaz o b20_escada, REPROVADO no Play de 25/11 00:13 (menor distância cápsula x caixas = -0,131 m nas duas escadas; desfeito).
// CAUSA (b26_escada/calcular.py -> calcular.txt, PROVA.txt): na SAÍDA e na ENTRADA pelo topo (pose_escada_mao_sair_topo /
// entrar_topo) o eixo do jogador atravessa o plano da parede por cima da borda da laje (a 0,019 m da parede, pés 0,36 m abaixo da
// laje); a cápsula tem raio 0,32 e as laterais ficam a 0,22 do meio: 0,195 - 0,007 - 0,32 = -0,131. Na subida/descida (eixo a
// 0,52 m da parede) a folga é +0,082 m. Ou seja: só o TRECHO DE CIMA da caixa do b20 é incompatível com o corpo.
// O QUE ESTE PÕE: as MESMAS 2 caixas por escada (filhos "T26_ColisorEscada", 5 cm de largura, da PAREDE até 15,5 cm), mas de
// chão + 25 cm até laje - 60 cm (o b20 ia até laje - 5 cm). Folga da cápsula real em todo o trajeto, pela conta: ver calcular.txt.
// NÃO cobre: degraus, sapata e as mãos-francesas do trecho de cima (a de laje - 12 cm em todas) — ali o corpo passa pela borda;
// fechar esse trecho exige que o jogador ignore o colisor (código do jogo), fora desta tarefa.
// Rodar FORA do Play, na nossa vez (trava do Unity em nome de T26 ou RODADA):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/t26_escada_colisor.cs" 600            (só lista)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/t26_escada_colisor_aplicar.cs" 600    (grava)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b26_escada/t26_escada_colisor_desfazer.cs" 600   (tira)
// O rs.sh não passa argumento: o modo é a constante MODO (este arquivo = "conferir"; _aplicar.cs e _desfazer.cs são cópias geradas por
// compilar.py). Só grava cena .../Gerado/Cidade/Setores/Perto_*; antes de salvar cada uma, escreve o caminho em
// rodada_b27_resultados/cenas_escada_a_gravar.txt e copia a cena e o .meta para rodada_b27_resultados/cenas_escada_antes/ (essas cenas
// ficam fora do git). Cena já aberta com alteração não salva de outra sessão NÃO é tocada. O desfazer remove só os filhos de nome
// "T26_ColisorEscada" cujo pai é Casa_*_EscadaMao_<id> (serve também para caixas deixadas pelo b20).
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  /// <summary>O tools/rs.sh NÃO passa argumento ao script: "conferir" = só lista; "aplicar" = grava; "desfazer" = remove o que o aplicar pôs.</summary>
  const string MODO = "conferir";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/rodada_b27_resultados/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  /// <summary>Nome dos filhos criados: é por ele (e pelo pai Casa_*_EscadaMao_id) que o desfazer acha o que remover.</summary>
  const string NOME = "T26_ColisorEscada";
  const string SETORES = "/Gerado/Cidade/Setores/Perto_";
  /// <summary>Medidas do gerador (tools/escadas_mao_blender.py): sapata = meia chapa de 5 cm além do eixo da lateral, para a frente e para o lado.</summary>
  const float SAPATA = 0.05f;
  /// <summary>Meia caixa "lateral" de EscadasMaoImportar.cs:67 (0,05 m): a caixa nova tem a mesma largura e acaba na face de trás dela.</summary>
  const float MEIA_LATERAL = 0.025f;
  /// <summary>Folga da conferência "o desenho está onde o plano diz" e recuos da caixa: acima do chão e abaixo do piso da laje.</summary>
  const float TOL = 0.01f, BASE = 0.25f, ABAIXO_DA_LAJE = 0.05f;   // b27 TOPO INTEIRO: de volta a 0,05 (cobre todas as mãos-francesas); o jogador ignora as caixas (IgnorarJogador) //   // 0,60 (era 0,05 no b20): abaixo do trecho em que o corpo passa a borda da laje
  static readonly System.Text.RegularExpressions.Regex RX = new System.Text.RegularExpressions.Regex(@"^Casa_.+_EscadaMao_(\d+)$");

  /// <summary>Uma escada que passou na conferência e vai ganhar as duas caixas.</summary>
  class Item { public Transform t; public PipaVerse.EscadaMaoDef e; public string linha; }

  /// <summary>MeshFilter do menor LOD que tem malha (último nível do LODGroup para trás); sem LODGroup, o do próprio objeto.</summary>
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

  /// <summary>Cantos da caixa da malha no mundo: maior avanço ao longo de d a partir de pe (plano horizontal) e altura máxima.</summary>
  static float Avanco(MeshFilter mf, Vector3 pe, Vector3 d, out float yMax) {
    var mb = mf.sharedMesh.bounds; var W = mf.transform.localToWorldMatrix; yMax = float.MinValue; float a = float.MinValue;
    for (int q = 0; q < 8; q++) {
      var c = W.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((q & 1) == 0 ? -1f : 1f, (q & 2) == 0 ? -1f : 1f, (q & 4) == 0 ? -1f : 1f)));
      yMax = Mathf.Max(yMax, c.y); a = Mathf.Max(a, Vector3.Dot(new Vector3(c.x - pe.x, 0f, c.z - pe.z), d));
    }
    return a;
  }

  /// <summary>Camada da parede atrás da escada: 1º colisor que não é dela, nem uma "lateral", nem caixa nossa, num raio de fora para a parede.</summary>
  static int CamadaDaParede(Transform t, PipaVerse.EscadaMaoDef e, out string como) {
    var origem = e.Pe + e.Normal * 0.8f + Vector3.up * ((e.topo + e.chao) * 0.5f);
    foreach (var h in Physics.RaycastAll(origem, -e.Normal, 1.3f, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) {
      if (h.collider.transform.IsChildOf(t) || h.collider.name == "lateral" || h.collider.name == NOME) continue;
      como = "raio:" + h.collider.name; return h.collider.gameObject.layer;
    }
    como = "mantida"; return t.gameObject.layer;
  }

  /// <summary>Copia a cena e o .meta para pasta/(caminho da cena). Devolve null se as cópias existem e têm o tamanho do original.</summary>
  static string Guardar(string caminho, string pasta, bool sobrescrever) {
    foreach (var suf in new[] { "", ".meta" }) {
      string o = Path.GetFullPath(caminho + suf), d = Path.Combine(pasta, caminho + suf);
      if (!File.Exists(o)) return "não existe " + o;
      Directory.CreateDirectory(Path.GetDirectoryName(d));
      if (File.Exists(d) && !sobrescrever) continue;   // já guardada numa rodada anterior: a mais antiga é o "antes" de verdade
      File.Copy(o, d, sobrescrever);
      if (new FileInfo(o).Length != new FileInfo(d).Length) return "cópia com tamanho diferente: " + d;
    }
    return null;
  }

  /// <summary>Cria uma caixa atrás da lateral do lado s (-1 ou +1), filha da escada desenhada, em medidas do MUNDO.</summary>
  static void Caixa(Transform t, PipaVerse.EscadaMaoDef e, float s, int camada) {
    var n = e.Normal; var tg = new Vector3(e.nz, 0f, -e.nx); float prof = e.afasta - MEIA_LATERAL, y0 = e.chao + BASE, y1 = e.topo - ABAIXO_DA_LAJE;
    var go = new GameObject(NOME) { isStatic = t.gameObject.isStatic, layer = camada };
    go.transform.SetParent(t, true);
    var p = e.Pe + n * (prof * 0.5f) + tg * (e.meia_largura * s);
    go.transform.SetPositionAndRotation(new Vector3(p.x, (y0 + y1) * 0.5f, p.z), Quaternion.LookRotation(n, Vector3.up));
    float k = go.transform.lossyScale.x;   // escala uniforme conferida antes (senão a escada é recusada)
    go.AddComponent<BoxCollider>().size = new Vector3(2f * MEIA_LATERAL, y1 - y0, prof) / k;
    go.AddComponent<PipaVerse.Mundo.IgnorarJogador>();   // b27 TOPO INTEIRO: o CharacterController do jogador não colide com esta caixa
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: dentro do Play — rodar fora do Play";
    bool aplicar = MODO == "aplicar", desfazer = MODO == "desfazer", grava = aplicar || desfazer;
    if (grava) {
      string dono = File.Exists(TRAVA) ? File.ReadAllText(TRAVA) : null;
      if (dono == null || !(dono.Contains("T26") || dono.Contains("RODADA"))) return "RECUSADO: " + MODO + " sem a trava do Unity em nome de T26/RODADA (" + (dono == null ? "sem trava" : dono.Trim()) + "). Nada gravado.";
    }
    Directory.CreateDirectory(SAIDA);
    var sb = new System.Text.StringBuilder(); var previstas = new List<string>();
    var plano = new Dictionary<int, PipaVerse.EscadaMaoDef>(); foreach (var e in PipaVerse.EscadasMao.Todas) plano[e.id] = e;
    var abertas = new HashSet<string>(); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded && !string.IsNullOrEmpty(s.path)) abertas.Add(s.path); }
    var caminhos = new List<string>(abertas); int pertoTotal = 0;
    foreach (var g in AssetDatabase.FindAssets("t:Scene Perto_")) {
      var p = AssetDatabase.GUIDToAssetPath(g); if (!p.Contains(SETORES) || caminhos.Contains(p)) continue;
      pertoTotal++; if (File.ReadAllText(p).Contains(desfazer ? NOME : "EscadaMao")) caminhos.Add(p);   // só abre a cena que cita (lido do disco)
    }
    int total = 0, ja = 0, outroColisor = 0, ganhou = 0, caixas = 0, recusadas = 0, semPlano = 0, semMalha = 0, semParede = 0, salvas = 0, naoSalvas = 0, removidas = 0, cenasNaoTocadas = 0;
    foreach (var caminho in caminhos) {
      bool eraAberta = abertas.Contains(caminho), podeGravar = caminho.Contains(SETORES);
      Scene cena = default(Scene); bool abriu = false;
      try {
        cena = eraAberta ? SceneManager.GetSceneByPath(caminho) : EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive); abriu = !eraAberta;
        bool sujaAntes = cena.isDirty; Physics.SyncTransforms();
        var fazer = new List<Item>(); var tirar = new List<GameObject>();
        foreach (var raiz in cena.GetRootGameObjects())
          foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
            var m = RX.Match(t.name); if (!m.Success) continue;
            total++;
            var nossos = new List<GameObject>(); foreach (Transform f in t) if (f.name == NOME) nossos.Add(f.gameObject);
            string linha = $"{caminho} / {t.name}";
            if (desfazer) { if (nossos.Count > 0) { tirar.AddRange(nossos); sb.AppendLine($"  {(podeGravar ? "TIRA" : "NÃO TIRA (cena fora de Setores/Perto_)")}     {linha} | {nossos.Count} caixa(s) {NOME}"); } continue; }
            if (nossos.Count > 0) { ja++; sb.AppendLine($"  JÁ TEM   {linha} | {nossos.Count} caixa(s) {NOME}"); continue; }
            var cols = t.GetComponentsInChildren<Collider>(true);
            if (cols.Length > 0) { outroColisor++; sb.AppendLine($"  OUTRO COLISOR (não mexida) {linha} | {string.Join(",", cols.Select(c => c.GetType().Name + ":" + c.name))}"); continue; }
            int id = int.Parse(m.Groups[1].Value);
            if (!plano.TryGetValue(id, out var e)) { semPlano++; sb.AppendLine($"  SEM PLANO (não mexida) {linha}"); continue; }
            var mf = MenorLod(t);
            if (mf == null) { semMalha++; sb.AppendLine($"  SEM MALHA (não mexida) {linha}"); continue; }
            // O desenho está onde o plano diz? Caixa da malha x medidas do gerador: frente = afasta + sapata; trás = parede (0);
            // maior lado = meia_largura + sapata; topo = piso da laje. Folga de 1 cm. As 4 deslocadas (4001, 4002, 4011, 4012) caem no lado.
            // Decidem SÓ as 3 medidas que o Unity já mediu às 16:14 (frente, maior lado, topo); o recuo e o outro lado saem na linha para conferir.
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
            fazer.Add(new Item { t = t, e = e, linha = linha + $" | 2 caixas {2f * MEIA_LATERAL:0.000} x {e.topo - ABAIXO_DA_LAJE - e.chao - BASE:0.000} x {e.afasta - MEIA_LATERAL:0.000} m (avanço 0,000…{e.afasta - MEIA_LATERAL:0.000}, atrás da caixa \"lateral\")" });
          }
        int nMexer = desfazer ? tirar.Count : fazer.Count;
        if (nMexer > 0 && !podeGravar) { cenasNaoTocadas++; sb.AppendLine($"  CENA NÃO TOCADA (fora de Setores/Perto_): {caminho} — {nMexer} escada(s)/caixa(s)"); if (!desfazer) recusadas += nMexer; continue; }
        if (nMexer > 0 && !grava) { previstas.Add(caminho); ganhou += fazer.Count; foreach (var it in fazer) sb.AppendLine("  GANHARIA " + it.linha); continue; }
        if (nMexer == 0) continue;
        if (sujaAntes) { cenasNaoTocadas++; sb.AppendLine($"  CENA NÃO TOCADA (aberta com alteração não salva de outra sessão): {caminho} — {nMexer} pendente(s)"); continue; }
        // a lista e a cópia vêm ANTES de qualquer mudança na cena
        File.AppendAllText(SAIDA + "cenas_escada_a_gravar.txt", $"{System.DateTime.Now:dd/MM/yyyy HH:mm:ss} {MODO} {caminho} ({nMexer}){System.Environment.NewLine}");
        string erro = Guardar(caminho, SAIDA + (desfazer ? "cenas_escada_antes_desfazer/" : "cenas_escada_antes/"), desfazer);
        if (erro != null) { cenasNaoTocadas++; sb.AppendLine($"  CENA NÃO TOCADA (cópia de segurança falhou: {erro}): {caminho}"); continue; }
        if (desfazer) { foreach (var go in tirar) Object.DestroyImmediate(go); }
        else foreach (var it in fazer) {
          int camada = CamadaDaParede(it.t, it.e, out string como); if (como == "mantida") semParede++;
          Caixa(it.t, it.e, -1f, camada); Caixa(it.t, it.e, 1f, camada);
          sb.AppendLine($"  GANHOU   {it.linha} | camada das caixas {camada} ({como})");
        }
        EditorSceneManager.MarkSceneDirty(cena);
        if (EditorSceneManager.SaveScene(cena)) { salvas++; if (desfazer) removidas += tirar.Count; else { ganhou += fazer.Count; caixas += 2 * fazer.Count; } }
        else { naoSalvas++; sb.AppendLine("  NÃO SALVOU (a cópia de antes está em " + SAIDA + "): " + caminho); }
      } catch (System.Exception ex) { sb.AppendLine($"ERRO em {caminho}: {ex}"); }
      finally { if (abriu && cena.IsValid()) EditorSceneManager.CloseScene(cena, true); }
    }
    string res = desfazer
      ? $"DESFEITO [{NOME}]: cenas Perto_* de setor {pertoTotal}; cenas vistas {caminhos.Count}; caixas removidas {removidas}; cenas salvas {salvas}; cenas que NÃO salvaram {naoSalvas}; cenas não tocadas {cenasNaoTocadas}"
      : $"{(aplicar ? "APLICADO" : "SÓ LISTA (nada gravado)")} [2 BoxCollider \"{NOME}\" atrás das laterais, até laje - {ABAIXO_DA_LAJE:0.00} m]: cenas Perto_* de setor {pertoTotal}; cenas vistas {caminhos.Count}; escadas de mão desenhadas (Casa_*_EscadaMao_<id>) {total}; já tinham as caixas {ja}; {(aplicar ? "GANHARAM" : "ganhariam")} {ganhou} (caixas criadas {caixas}); RECUSADAS (ficam sem) {recusadas}; com outro colisor {outroColisor}; sem plano {semPlano}; sem malha {semMalha}; camada mantida por não achar a parede {semParede}; cenas salvas {salvas}; cenas que NÃO salvaram {naoSalvas}; cenas não tocadas {cenasNaoTocadas}; plano {plano.Count} escadas";
    if (!grava) File.WriteAllText(SAIDA + "cenas_escada_a_gravar_previsto.txt", string.Join(System.Environment.NewLine, previstas) + System.Environment.NewLine);
    File.WriteAllText(SAIDA + (aplicar ? "t26_escada_colisor_aplicar_saida.txt" : desfazer ? "t26_escada_colisor_desfazer_saida.txt" : "t26_escada_colisor_saida.txt"), res + System.Environment.NewLine + sb);
    return res;
  }
}

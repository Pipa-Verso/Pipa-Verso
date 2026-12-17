// 24/11/2026 (T26 b19_escada) — COLISOR NAS ESCADAS DE MÃO DESENHADAS (Casa_<grupo>_EscadaMao_<id>, cenas Perto_*).
// Fato (Play de 24/11, caso w1_V-45): o laço da rabiola entrou 11 mm em Perto_-1_0/Casa_G36_EscadaMao_4027. Essa malha é o DESENHO da
// escada de agarrar 4027 (tools/escadas_mao_plano.json); o que tem colisor é outro objeto, EscadasMao/EscadaMao_4027 da cena principal:
// só 2 caixas "lateral" de 5 cm (Assets/PipaVerse/Editor/EscadasMaoImportar.cs:59-67). Degraus e mãos-francesas não têm colisor.
// Rodar FORA do Play, na nossa vez (trava do Unity em nome de T26 ou RODADA):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19_escada/t26_escada_colisor.cs" 600           (só lista)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19_escada/t26_escada_colisor_aplicar.cs" 600   (grava)
// O rs.sh não passa argumento: o modo é a constante MODO (este arquivo = "conferir"; o _aplicar.cs é a cópia com "aplicar", gerada
// por compilar.py). "aplicar": em cada cena aberta e em cada cena Perto_* cujo arquivo cita "EscadaMao" (aberta por cima, UMA de cada
// vez, salva e fechada), põe MeshCollider NÃO convexo com a malha do menor LOD em cada Casa_*_EscadaMao_<id> sem colisor; camada = a
// da parede atrás (raio pela frente; senão fica a que tinha).
// ESCALADA DO JOGADOR: ela não usa colisor para achar a escada (EscadasMao.NoPe/NoTopo comparam posição com o plano, Scripts/
// EscadasMao.cs:36-70) e sobe com a cápsula desligada (cc.enabled = false, :153 e :178). O colisor novo só pode atrapalhar se a malha
// sair do envelope que as "lateral" já ocupam. Por isso, com plano, só ganha colisor a escada cuja malha (a) não passa do piso da laje
// (topo + 3 cm: nada no vão da mureta) e (b) não avança para fora da parede além da face da frente das laterais (afasta + 2,5 cm +
// 1,2 cm) e (c) não sai de lado além das laterais (meia_largura + 2,5 cm + 6 cm). A que não passa fica SEM colisor e sai listada como RISCO. As outras escadas desenhadas (Predio_*_EscadaMao, EscadaMao.###
// das torres, Pavilhao_EscadaMao) são só listadas: não foi medida penetração nelas e não se mexe nas torres.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  /// <summary>O tools/rs.sh NÃO passa argumento ao script: o modo é esta constante ("conferir" = só lista; "aplicar" = grava).</summary>
  const string MODO = "conferir";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19_escada/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  /// <summary>Folgas do envelope: acima do piso da laje e à frente da face das caixas "lateral" (meia caixa = 2,5 cm).</summary>
  const float FOLGA_TOPO = 0.03f, MEIA_LATERAL = 0.025f, FOLGA_FRENTE = 0.012f, FOLGA_LADO = 0.06f;
  static readonly System.Text.RegularExpressions.Regex RX = new System.Text.RegularExpressions.Regex(@"^Casa_.+_EscadaMao_(\d+)$");

  /// <summary>MeshFilter do menor LOD que tem malha (último nível do LODGroup para trás); sem LODGroup, o do próprio objeto.</summary>
  static MeshFilter MenorLod(Transform t, out string qual) {
    var lg = t.GetComponent<LODGroup>();
    if (lg != null) {
      var lods = lg.GetLODs();
      for (int i = lods.Length - 1; i >= 0; i--)
        foreach (var r in lods[i].renderers) {
          var f = r != null ? r.GetComponent<MeshFilter>() : null;
          if (f != null && f.sharedMesh != null) { qual = "LOD" + i + " de " + lods.Length; return f; }
        }
    }
    qual = "sem LODGroup"; var mf = t.GetComponent<MeshFilter>(); if (mf == null) mf = t.GetComponentInChildren<MeshFilter>(true);
    return mf != null && mf.sharedMesh != null ? mf : null;
  }

  static int Triangulos(Mesh m) { long n = 0; for (int s = 0; s < m.subMeshCount; s++) n += m.GetIndexCount(s); return (int)(n / 3); }

  /// <summary>Cantos da caixa da malha no mundo: devolve a altura máxima e o maior avanço ao longo de n a partir de pe.</summary>
  static void Envelope(MeshFilter mf, Vector3 pe, Vector3 n, out float yMax, out float frente, out Bounds mundo) {
    var mb = mf.sharedMesh.bounds; var W = mf.transform.localToWorldMatrix; yMax = float.MinValue; frente = float.MinValue; mundo = new Bounds(W.MultiplyPoint3x4(mb.center), Vector3.zero);
    for (int q = 0; q < 8; q++) {
      var c = W.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((q & 1) == 0 ? -1f : 1f, (q & 2) == 0 ? -1f : 1f, (q & 4) == 0 ? -1f : 1f)));
      mundo.Encapsulate(c); yMax = Mathf.Max(yMax, c.y); frente = Mathf.Max(frente, Vector3.Dot(new Vector3(c.x - pe.x, 0f, c.z - pe.z), n));
    }
  }

  /// <summary>Camada da parede atrás da escada: 1º colisor que não é dela nem uma "lateral", num raio de fora para a parede.</summary>
  static int CamadaDaParede(Transform t, Vector3 origem, Vector3 dir, float dist, out string como) {
    foreach (var h in Physics.RaycastAll(origem, dir, dist, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance)) {
      if (h.collider.transform.IsChildOf(t) || h.collider.name == "lateral") continue;
      como = "raio:" + h.collider.name; return h.collider.gameObject.layer;
    }
    como = "mantida"; return t.gameObject.layer;
  }

  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: dentro do Play — rodar fora do Play";
    bool aplicar = MODO == "aplicar";
    if (aplicar) {
      string dono = System.IO.File.Exists(TRAVA) ? System.IO.File.ReadAllText(TRAVA) : null;
      if (dono == null || !(dono.Contains("T26") || dono.Contains("RODADA"))) return "RECUSADO: aplicar sem a trava do Unity em nome de T26/RODADA (" + (dono == null ? "sem trava" : dono.Trim()) + "). Nada gravado.";
    }
    var sb = new System.Text.StringBuilder();
    var plano = new Dictionary<int, PipaVerse.EscadaMaoDef>(); foreach (var e in PipaVerse.EscadasMao.Todas) plano[e.id] = e;
    var abertas = new HashSet<string>(); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded && !string.IsNullOrEmpty(s.path)) abertas.Add(s.path); }
    var caminhos = new List<string>(abertas); int pertoTotal = 0;
    foreach (var g in AssetDatabase.FindAssets("t:Scene Perto_")) {
      var p = AssetDatabase.GUIDToAssetPath(g); if (!System.IO.Path.GetFileName(p).StartsWith("Perto_") || caminhos.Contains(p)) continue;
      pertoTotal++; if (System.IO.File.ReadAllText(p).Contains("EscadaMao")) caminhos.Add(p);   // só abre a cena que cita escada (lido do disco)
    }
    int total = 0, ja = 0, ganhou = 0, semMalha = 0, risco = 0, semPlano = 0, semParede = 0, salvas = 0, outras = 0, outrasSem = 0, agarrar = 0;
    try {
      foreach (var caminho in caminhos) {
        bool eraAberta = abertas.Contains(caminho);
        var cena = eraAberta ? SceneManager.GetSceneByPath(caminho) : EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
        Physics.SyncTransforms(); int g0 = ganhou;
        foreach (var raiz in cena.GetRootGameObjects())
          foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
            if (!t.name.Contains("EscadaMao") || t.name == "EscadasMao") continue;
            var cols = t.GetComponentsInChildren<Collider>(true); string dc = cols.Length == 0 ? "sem colisor" : string.Join(",", cols.Select(c => c.GetType().Name + (c.isTrigger ? "(gatilho)" : "") + ":" + c.name));
            var m = RX.Match(t.name);
            if (!m.Success) {
              if (t.parent != null && t.parent.name == "EscadasMao") { agarrar++; sb.AppendLine($"  AGARRAR  {caminho} / {t.name} | camada {t.gameObject.layer} | {dc}"); continue; }
              if (t.name.EndsWith("_medio")) continue;   // LOD de longe (cenas Medio_*): não é onde a pipa bate
              outras++; if (cols.Length == 0) outrasSem++;
              var mo = MenorLod(t, out string qo);
              sb.AppendLine($"  OUTRA    {caminho} / {t.name} | camada {t.gameObject.layer} | {dc} | {(mo != null ? Triangulos(mo.sharedMesh) + " tri (" + qo + ")" : "sem malha")} | NÃO mexida por este script");
              continue;
            }
            total++;
            int id = int.Parse(m.Groups[1].Value); plano.TryGetValue(id, out var e);
            var mf = MenorLod(t, out string qual);
            if (mf == null) { semMalha++; sb.AppendLine($"  SEM MALHA {caminho} / {t.name} | {dc}"); continue; }
            string linha = $"{caminho} / {t.name} | camada {t.gameObject.layer} | {dc} | {Triangulos(mf.sharedMesh)} tri ({qual}, legível {mf.sharedMesh.isReadable})";
            if (cols.Length > 0) { ja++; sb.AppendLine("  JÁ TEM   " + linha); continue; }
            Vector3 origem, dir; float dist; Bounds mundo;
            if (e != null) {
              Envelope(mf, e.Pe, e.Normal, out float yMax, out float frente, out mundo);
              float limF = e.afasta + MEIA_LATERAL + FOLGA_FRENTE;
              linha += $" | plano {id}: topo da malha {yMax:0.000} (laje {e.topo:0.000}), avanço {frente:0.000} m (laterais até {e.afasta + MEIA_LATERAL:0.000})";
              // (c) de lado: 4 desenhos (4001, 4002, 4011, 4012) estão no disco 0,96–1,72 m fora do lugar da escada de agarrar (duplicado.txt)
              var tg = new Vector3(e.nz, 0f, -e.nx); Envelope(mf, e.Pe, tg, out _, out float ladoA, out _); Envelope(mf, e.Pe, -tg, out _, out float ladoB, out _);
              float lado = Mathf.Max(ladoA, ladoB); linha += $", de lado {lado:0.000} m (laterais até {e.meia_largura + MEIA_LATERAL:0.000})";
              if (yMax > e.topo + FOLGA_TOPO || frente > limF || lado > e.meia_largura + MEIA_LATERAL + FOLGA_LADO) { risco++; sb.AppendLine("  RISCO (sem colisor: sai do envelope das laterais) " + linha); continue; }
              origem = e.Pe + e.Normal * 0.8f + Vector3.up * ((e.topo + e.chao) * 0.5f); dir = -e.Normal; dist = 1.3f;
            } else {
              semPlano++; Envelope(mf, Vector3.zero, Vector3.forward, out _, out _, out mundo);
              origem = mundo.center + t.forward * 0.8f; dir = -t.forward; dist = 1.6f; linha += " | SEM plano (não é escada de agarrar)";
            }
            ganhou++;
            if (aplicar) {
              int camada = CamadaDaParede(t, origem, dir, dist, out string como); if (como == "mantida") semParede++;
              var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.convex = false; mc.sharedMesh = mf.sharedMesh; mf.gameObject.layer = camada;
              linha += $" | camada nova {camada} ({como})";
            }
            sb.AppendLine((aplicar ? "  GANHOU   " : "  GANHARIA ") + linha);
          }
        if (aplicar && ganhou > g0) { EditorSceneManager.MarkSceneDirty(cena); if (EditorSceneManager.SaveScene(cena)) salvas++; else sb.AppendLine("  NÃO SALVOU: " + caminho); }
        if (!eraAberta) EditorSceneManager.CloseScene(cena, true);
      }
    } catch (System.Exception ex) { sb.AppendLine("ERRO: " + ex); }
    string res = $"{(aplicar ? "APLICADO" : "SÓ LISTA (nada gravado)")} [MeshCollider não convexo, menor LOD]: cenas Perto_* no projeto {pertoTotal}; cenas vistas {caminhos.Count}; escadas de mão desenhadas (Casa_*_EscadaMao_<id>) {total}; já tinham colisor {ja}; {(aplicar ? "GANHARAM colisor" : "ganhariam colisor")} {ganhou}; RISCO para a escalada (ficam sem) {risco}; sem plano {semPlano}; sem malha {semMalha}; camada mantida por não achar a parede {semParede}; cenas salvas {salvas}; escadas de agarrar (EscadasMao/EscadaMao_<id>) vistas {agarrar}; outras escadas desenhadas {outras} (sem colisor {outrasSem}); plano {plano.Count} escadas";
    System.IO.File.WriteAllText(PASTA + (aplicar ? "t26_escada_colisor_aplicar_saida.txt" : "t26_escada_colisor_saida.txt"), res + System.Environment.NewLine + sb);
    return res;
  }
}

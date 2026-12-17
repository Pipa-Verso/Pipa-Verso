// 24/11/2026 (T26 b20) — DESFAZER o colisor das guarnições de janela posto por b19/t26_guarnicoes_colisor_aplicar.cs em 24/11 16:15
// (454 MeshCollider no filho LOD2 de cada Guarnicao_*_janela, 16 cenas Perto_* de Assets/PipaVerse/Gerado/Cidade/Setores — fora do git).
// Versão revista do b19/t26_guarnicoes_colisor_desfazer_aplicar.cs. O que muda em relação a ele:
//   - abre SÓ as 16 cenas da lista (o do b19 abre as 863 Perto_* do projeto, uma a uma, sem soltar memória entre elas);
//   - conta ANTES e DEPOIS em cada cena (recontando a cena depois de remover) e o total (esperado 454 -> 0);
//   - solta a memória entre as cenas (EditorUtility.UnloadUnusedAssetsImmediate + Resources.UnloadUnusedAssets + GC);
//   - cena da lista que já está aberta COM alteração não salva não é tocada (salvar gravaria o trabalho de outra sessão): fica PENDENTE;
//   - não mexe na camada: no disco (b20/guarnicoes_contagem_disco.txt) os 454 LOD2 estão na camada 0, igual ao LOD0 e à guarnição.
// Rodar FORA do Play, na nossa vez (trava do Unity tools/.trava_unity/dono.txt com T26 ou RODADA), sem argumento (o rs.sh não passa):
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_guarnicoes_colisor_contar.cs" 600     (só conta, nada gravado)
//   bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/t26_guarnicoes_colisor_desfazer.cs" 600   (remove e salva)
// O modo é a constante MODO (este arquivo = "desfazer"; o _contar.cs é a cópia com "conferir", gerada por b20/compilar.py).
// NOSSO (e só isto é removido) = MeshCollider no objeto do MeshFilter que o _aplicar usou (filho "LOD2" da guarnição; sem LOD2, o do
// LOD0) e cuja sharedMesh é a malha desse mesmo MeshFilter. Antes do _aplicar a contagem deu "já tinham colisor 0".
// NÃO é tocado: qualquer colisor fora de Guarnicao_*_janela; BoxCollider; MeshCollider com outra malha ou em outro objeto.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  /// <summary>"conferir" = só conta (nada gravado, não exige trava). "desfazer" = remove os MeshCollider nossos e salva a cena que mudou.</summary>
  const string MODO = "desfazer";
  const string PASTA_SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b20/";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";
  const string SETORES = "Assets/PipaVerse/Gerado/Cidade/Setores/";
  const int ESPERADO = 454;
  /// <summary>As 16 cenas que o _aplicar salvou (tools/pedidos_2026-11-22/rodada_b19_resultados/cenas_alteradas_D.txt).</summary>
  static readonly string[] CENAS = {
    "Perto_-1_-1", "Perto_-1_-2", "Perto_-1_0", "Perto_-1_1", "Perto_-2_-1", "Perto_-2_-2", "Perto_-2_0", "Perto_-2_1",
    "Perto_0_-1", "Perto_0_-2", "Perto_0_0", "Perto_0_1", "Perto_1_-1", "Perto_1_-2", "Perto_1_0", "Perto_1_1" };

  /// <summary>O MeshFilter em que o _aplicar pôs o colisor: o do filho LOD2; sem LOD2 (ou sem malha), o do LOD0; senão o 1º da guarnição.</summary>
  static MeshFilter FiltroDoAplicar(Transform g) {
    var l2 = g.Find("LOD2"); var mf = l2 != null ? l2.GetComponent<MeshFilter>() : null;
    if (mf != null && mf.sharedMesh != null) return mf;
    var l0 = g.Find("LOD0"); return l0 != null ? l0.GetComponent<MeshFilter>() : g.GetComponentInChildren<MeshFilter>(true);
  }

  /// <summary>Conta na cena: guarnições de janela, colisores nossos (e os devolve em <paramref name="nossos"/>) e outros colisores dentro delas.</summary>
  static void Contar(Scene cena, List<MeshCollider> nossos, out int guarn, out int outros, System.Text.StringBuilder sb) {
    guarn = 0; outros = 0; nossos.Clear();
    foreach (var raiz in cena.GetRootGameObjects())
      foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
        if (!t.name.StartsWith("Guarnicao_") || !t.name.EndsWith("_janela")) continue;
        guarn++; var mf = FiltroDoAplicar(t);
        foreach (var c in t.GetComponentsInChildren<Collider>(true)) {
          var mc = c as MeshCollider;
          if (mc != null && mf != null && mf.sharedMesh != null && mc.gameObject == mf.gameObject && mc.sharedMesh == mf.sharedMesh) nossos.Add(mc);
          else { outros++; if (sb != null) sb.AppendLine($"    NÃO É NOSSO (fica): {t.name} / {c.name} [{c.GetType().Name}]"); }
        }
      }
  }

  /// <summary>Ponto de entrada do rs.sh. Devolve o resumo (a 1ª linha do arquivo de saída).</summary>
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: dentro do Play — rodar fora do Play";
    bool desfazer = MODO == "desfazer";
    string saida = PASTA_SAIDA + (desfazer ? "guarnicoes_desfazer_saida.txt" : "guarnicoes_contar_saida.txt");
    if (desfazer) {
      string dono = System.IO.File.Exists(TRAVA) ? System.IO.File.ReadAllText(TRAVA) : null;
      if (dono == null || !(dono.Contains("T26") || dono.Contains("RODADA"))) return "RECUSADO: desfazer sem a trava do Unity em nome de T26/RODADA (" + (dono == null ? "sem trava" : dono.Trim()) + "). Nada gravado.";
    }
    var sb = new System.Text.StringBuilder(); var nossos = new List<MeshCollider>();
    int tAntes = 0, tDepois = 0, tGuarn = 0, tOutros = 0, salvas = 0, vistas = 0, pendentes = 0;
    sb.AppendLine("cena; guarnições de janela; MeshCollider nossos ANTES; DEPOIS; outros colisores (ficam); o que foi feito");
    try {
      foreach (var n in CENAS) {
        string caminho = SETORES + n + ".unity";
        if (!System.IO.File.Exists(caminho)) { sb.AppendLine($"{n}; -; -; -; -; NÃO EXISTE no disco"); pendentes++; continue; }
        var cena = SceneManager.GetSceneByPath(caminho); bool eraAberta = cena.IsValid() && cena.isLoaded;
        if (eraAberta && cena.isDirty && desfazer) { sb.AppendLine($"{n}; -; -; -; -; PENDENTE: já estava aberta com alteração não salva — não toquei"); pendentes++; continue; }
        if (!eraAberta) cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
        vistas++;
        Contar(cena, nossos, out int guarn, out int outros, sb); int antes = nossos.Count, depois = antes; string feito = "só contagem";
        if (desfazer && antes > 0) {
          foreach (var mc in nossos) Object.DestroyImmediate(mc);
          Contar(cena, nossos, out guarn, out outros, null); depois = nossos.Count;
          EditorSceneManager.MarkSceneDirty(cena);
          if (EditorSceneManager.SaveScene(cena)) { salvas++; feito = "removidos e cena salva"; } else { feito = "REMOVIDOS MAS A CENA NÃO SALVOU"; pendentes++; }
        } else if (desfazer) feito = "nada a remover (não salva)";
        tAntes += antes; tDepois += depois; tGuarn += guarn; tOutros += outros;
        sb.AppendLine($"{n}; {guarn}; {antes}; {depois}; {outros}; {feito}");
        nossos.Clear();
        if (!eraAberta) EditorSceneManager.CloseScene(cena, true);
        EditorUtility.UnloadUnusedAssetsImmediate(); Resources.UnloadUnusedAssets(); System.GC.Collect();
      }
    } catch (System.Exception ex) { sb.AppendLine("ERRO (parou aqui; as cenas já salvas ficam como estão, rodar de novo continua): " + ex); pendentes++; }
    string res = $"{(desfazer ? "DESFEITO" : "SÓ CONTAGEM (nada gravado)")}: cenas vistas {vistas} de {CENAS.Length}; guarnições de janela {tGuarn}; MeshCollider nossos ANTES {tAntes} (esperado {ESPERADO}) -> DEPOIS {tDepois} (esperado {(desfazer ? 0 : ESPERADO)}); outros colisores dentro das guarnições (ficam) {tOutros}; cenas salvas {salvas}; pendências {pendentes} — {(pendentes == 0 && tDepois == (desfazer ? 0 : tAntes) ? "OK" : "CONFERIR")}";
    System.IO.File.WriteAllText(saida, res + System.Environment.NewLine + sb);
    return res;
  }
}

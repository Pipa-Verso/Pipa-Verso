// 24/11/2026 (T26 b19) — DESFAZER o colisor das guarnições de janela posto por t26_guarnicoes_colisor_aplicar.cs na RODADA_b19
// (454 MeshCollider em 16 cenas Perto_*, 24/11 16:15). As cenas ficam em Assets/PipaVerse/Gerado/ (.gitignore): git checkout NÃO
// desfaz e não há cópia de ANTES. Este script é o único caminho de volta. NUNCA RODOU (escrito com o Unity fechado).
// Rodar FORA do Play, na nossa vez (trava do Unity em nome de T26 ou RODADA):
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_guarnicoes_colisor_desfazer.cs" 600           (só conta)
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_guarnicoes_colisor_desfazer_aplicar.cs" 600   (grava)
// O rs.sh não passa argumento: o modo é a constante MODO (este arquivo = "conferir"; o _desfazer_aplicar.cs é a cópia com "desfazer").
// O QUE O _aplicar FEZ (e só isto é desfeito): em cada Guarnicao_*_janela sem colisor, AddComponent<MeshCollider> no filho "LOD2"
// (ou, sem LOD2, no objeto do MeshFilter do LOD0) com sharedMesh = a malha do próprio MeshFilter, e trocou a CAMADA desse mesmo
// objeto pela da parede atrás. Antes do _aplicar a contagem deu "já tinham colisor 0", então todo MeshCollider dentro de uma
// Guarnicao_*_janela cuja malha é a do MeshFilter do mesmo objeto é nosso.
// CAMADA: o _aplicar NÃO guardou a camada de antes. Ele só mexeu no objeto do colisor; os irmãos (LOD0/LOD1) e a guarnição (pai)
// ficaram como estavam. A camada devolvida é a do PAI (a guarnição); a saída lista cada objeto em que ela era diferente da atual.
// O que NÃO é tocado: BoxCollider, MeshCollider com outra malha, colisor fora de Guarnicao_*_janela, qualquer outro objeto.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  /// <summary>"conferir" = só conta (nada gravado). "desfazer" = remove os MeshCollider e devolve a camada; salva a cena que mudou.</summary>
  const string MODO = "conferir";
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b19/t26_guarnicoes_colisor_desfazer_saida.txt";
  const string TRAVA = "D:/Pipa Verse/Pipa-Verse/tools/.trava_unity/dono.txt";

  /// <summary>Ponto de entrada do rs.sh. Devolve o resumo (o mesmo que grava na 1ª linha de SAIDA).</summary>
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: dentro do Play — rodar fora do Play";
    bool desfazer = MODO.Split(' ').Contains("desfazer");
    if (desfazer) {
      string dono = System.IO.File.Exists(TRAVA) ? System.IO.File.ReadAllText(TRAVA) : null;
      if (dono == null || !(dono.Contains("T26") || dono.Contains("RODADA"))) return "RECUSADO: desfazer sem a trava do Unity em nome de T26/RODADA (" + (dono == null ? "sem trava" : dono.Trim()) + "). Nada gravado.";
    }
    var sb = new System.Text.StringBuilder();
    var abertas = new HashSet<string>(); for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i); if (s.isLoaded && !string.IsNullOrEmpty(s.path)) abertas.Add(s.path); }
    var caminhos = new List<string>(abertas);
    foreach (var g in AssetDatabase.FindAssets("t:Scene Perto_")) { var p = AssetDatabase.GUIDToAssetPath(g); if (System.IO.Path.GetFileName(p).StartsWith("Perto_") && !caminhos.Contains(p)) caminhos.Add(p); }
    int total = 0, nossos = 0, camadaMudou = 0, outros = 0, salvas = 0;
    try {
      foreach (var caminho in caminhos) {
        bool eraAberta = abertas.Contains(caminho);
        var cena = eraAberta ? SceneManager.GetSceneByPath(caminho) : EditorSceneManager.OpenScene(caminho, OpenSceneMode.Additive);
        int n0 = nossos, t0 = total;
        foreach (var raiz in cena.GetRootGameObjects())
          foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
            if (!t.name.StartsWith("Guarnicao_") || !t.name.EndsWith("_janela")) continue;
            total++;
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) {
              var mc = c as MeshCollider; var mf = c.GetComponent<MeshFilter>();
              // nosso = MeshCollider num filho da guarnição (nunca nela mesma: ali o _aplicar só punha a caixa) com a malha do MeshFilter do mesmo objeto
              if (mc == null || mf == null || mf.sharedMesh == null || mc.sharedMesh != mf.sharedMesh || c.transform == t) { outros++; sb.AppendLine($"  NÃO É NOSSO (fica): {caminho} / {t.name} / {c.name} [{c.GetType().Name}]"); continue; }
              nossos++;
              int atual = c.gameObject.layer, antes = t.gameObject.layer;
              if (atual != antes) { camadaMudou++; sb.AppendLine($"  camada {atual} -> {antes}: {caminho} / {t.name} / {c.name}"); }
              if (!desfazer) continue;
              var go = c.gameObject; Object.DestroyImmediate(mc); go.layer = antes;
            }
          }
        if (total > t0) sb.AppendLine($"  {caminho}: guarnições de janela {total - t0}, colisores nossos {nossos - n0}");
        if (desfazer && nossos > n0) { EditorSceneManager.MarkSceneDirty(cena); if (EditorSceneManager.SaveScene(cena)) salvas++; else sb.AppendLine("  NÃO SALVOU: " + caminho); }
        if (!eraAberta) EditorSceneManager.CloseScene(cena, true);
      }
    } catch (System.Exception ex) { sb.AppendLine("ERRO: " + ex); }
    string res = $"{(desfazer ? "DESFEITO" : "SÓ CONTAGEM (nada gravado)")}: cenas vistas {caminhos.Count}; guarnições de janela {total}; {(desfazer ? "MeshCollider REMOVIDOS" : "MeshCollider nossos (seriam removidos)")} {nossos} (esperado 454); camada {(desfazer ? "devolvida" : "a devolver")} em {camadaMudou}; colisores que não são nossos (ficam) {outros}; cenas salvas {salvas} (esperado 16 ao desfazer)";
    System.IO.File.WriteAllText(SAIDA, res + System.Environment.NewLine + sb);
    return res;
  }
}

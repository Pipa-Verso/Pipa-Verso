// 25/11/2026 (T26 b25) — RESERVA do t26_molduras_custo.cs: religa (enabled=true) os MeshCollider NOSSOS das Guarnicao_*_janela nas cenas
// CARREGADAS que estiverem desligados. Só é chamado pelo rodada_b25.sh quando a medição do custo não fechou no prazo (sem a linha
// "CUSTO DAS MOLDURAS"), para o teste da fita nunca rodar com moldura sem colisor. Só no Play; não grava cena; não cria nem destrói nada.
//   bash tools/rs.sh "/d/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t26_pipa_parede/b25_fita/t26_molduras_religar.cs" 30
// Identificação igual à do b20/t26_guarnicoes_colisor_contar.cs (objeto do MeshFilter do filho LOD2; sem LOD2, o do LOD0).
using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement;
public static class Script {
  static MeshFilter FiltroDoAplicar(Transform g) {
    var l2 = g.Find("LOD2"); var mf = l2 != null ? l2.GetComponent<MeshFilter>() : null;
    if (mf != null && mf.sharedMesh != null) return mf;
    var l0 = g.Find("LOD0"); return l0 != null ? l0.GetComponent<MeshFilter>() : g.GetComponentInChildren<MeshFilter>(true);
  }

  /// <summary>Ponto de entrada do rs.sh. Devolve "RELIGAR_OK ..." com as contagens.</summary>
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play (fora do Play nada fica desligado: o estado do Play nao e salvo)";
    int guarn = 0, nossos = 0, religados = 0;
    for (int i = 0; i < SceneManager.sceneCount; i++) {
      var s = SceneManager.GetSceneAt(i); if (!s.isLoaded) continue;
      foreach (var raiz in s.GetRootGameObjects())
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true)) {
          if (!t.name.StartsWith("Guarnicao_") || !t.name.EndsWith("_janela")) continue;
          guarn++; var mf = FiltroDoAplicar(t); if (mf == null) continue;
          foreach (var mc in t.GetComponentsInChildren<MeshCollider>(true)) {
            if (mc.gameObject != mf.gameObject) continue;
            nossos++; if (!mc.enabled) { mc.enabled = true; religados++; }
          }
        }
    }
    return $"RELIGAR_OK guarnicoes={guarn} colisores_nossos={nossos} religados={religados}";
  }
}

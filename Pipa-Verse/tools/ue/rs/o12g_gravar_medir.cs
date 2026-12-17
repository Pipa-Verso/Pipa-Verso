// O12G — grava a cena aberta (fora do Play) e mede os prédios novos: quantos, triângulos LOD0/LOD1, colisores; e confere que
// não sobrou nenhuma raiz antiga (Predio_<nome> com malha dos .glb antigos) nem as torres/Laje Nova mexidas.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var lps = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.name.StartsWith("LP_") || l.name.Contains("Praca_Casa2_LP")).ToList();
    long t0 = 0, t1 = 0; int box = 0, mesh = 0;
    foreach (var lg in lps) { var lods = lg.GetLODs();
      foreach (var r in lods[0].renderers) if (r) t0 += r.GetComponent<MeshFilter>().sharedMesh.triangles.LongLength / 3;
      foreach (var r in lods[1].renderers) if (r) t1 += r.GetComponent<MeshFilter>().sharedMesh.triangles.LongLength / 3;
      box += lg.GetComponents<BoxCollider>().Length; mesh += lg.GetComponentsInChildren<MeshCollider>(true).Length; }
    var velhos = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(m => m.sharedMesh != null && (AssetDatabase.GetAssetPath(m.sharedMesh).Contains("/PrediosCentro/") || AssetDatabase.GetAssetPath(m.sharedMesh).EndsWith("Praca_Casa2.glb") || AssetDatabase.GetAssetPath(m.sharedMesh).EndsWith("Predio1.glb")));
    var torres = GameObject.Find("Elevadores_Torres"); int nt = torres ? torres.transform.childCount : -1;
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool ok = EditorSceneManager.SaveScene(cena);
    return $"gravada={ok} | prédios/mansões novos {lps.Count} | tri LOD0 {t0} LOD1 {t1} | BoxCollider {box} MeshCollider {mesh} | malhas antigas (PrediosCentro/Praca_Casa2/Predio1) ainda na cena: {velhos} | Elevadores_Torres filhos {nt}";
  }
}

// [16/10/2026] Lista carros/veículos de modelo real na cena (estacionados, cenário) — para trocar pelos sem marca
using UnityEngine; using UnityEditor; using System.Linq; using UnityEngine.SceneManagement;
public static class Script {
    public static string Run() {
        var sb = new System.Text.StringBuilder();
        var chave = new[] { "carro", "fusca", "chevette", "kia", "voyage", "onibus", "caminhao", "gaz", "beetle", "sportage", "caio", "busscar", "suv" };
        for (int s = 0; s < SceneManager.sceneCount; s++) {
            var sc = SceneManager.GetSceneAt(s); if (!sc.isLoaded) continue;
            sb.Append("CENA ").Append(sc.name).Append('\n');
            foreach (var r in sc.GetRootGameObjects())
                foreach (var t in r.GetComponentsInChildren<Transform>(true)) {
                    var n = t.name.ToLowerInvariant();
                    if (!chave.Any(k => n.Contains(k))) continue;
                    if (t.parent != null && chave.Any(k => t.parent.name.ToLowerInvariant().Contains(k))) continue;   // só o topo de cada grupo
                    var mf = t.GetComponentInChildren<MeshFilter>(true);
                    var src = mf && mf.sharedMesh ? AssetDatabase.GetAssetPath(mf.sharedMesh) : "-";
                    var pf = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                    sb.Append($"  {GetPath(t)} ativo={t.gameObject.activeInHierarchy} pos={t.position} filhos={t.childCount} malha={src} prefab={pf}\n");
                }
        }
        return sb.ToString();
    }
    static string GetPath(Transform t) { var p = t.name; while (t.parent != null) { t = t.parent; p = t.name + "/" + p; } return p; }
}

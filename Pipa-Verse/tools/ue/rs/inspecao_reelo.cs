// [Reelo City -> Unity, 05/10] So leitura: raizes da cena ativa, filhos de ReeloCity e CenarioBlender (ativos, renderers, limites), cameras.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
    static string Lim(GameObject g) {
        var rs = g.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) return "sem renderer";
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return $"r={rs.Length} min={b.min:F0} max={b.max:F0}";
    }
    public static string Run() {
        var sb = new System.Text.StringBuilder(); var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        sb.AppendLine($"cena {cena.path} suja={cena.isDirty} play={EditorApplication.isPlaying}");
        foreach (var raiz in cena.GetRootGameObjects()) {
            sb.AppendLine($"RAIZ {raiz.name} ativo={raiz.activeSelf} pos={raiz.transform.position} {Lim(raiz)}");
            if (raiz.name == "ReeloCity" || raiz.name == "CenarioBlender")
                foreach (Transform f in raiz.transform) {
                    sb.AppendLine($"   {f.name} ativo={f.gameObject.activeSelf} filhos={f.childCount} {Lim(f.gameObject)} col={f.GetComponentsInChildren<Collider>(true).Count(c => c.enabled && c.gameObject.activeInHierarchy)}");
                    if (f.name.StartsWith("Cidade_original") || f.name.StartsWith("Morro") || f.name == "Panorama")
                        foreach (Transform g in f) if (g.name.StartsWith("Morro") || g.name.StartsWith("Grama") || g.name.StartsWith("Mata") || f.name == "Panorama") sb.AppendLine($"      {g.name} ativo={g.gameObject.activeSelf} {Lim(g.gameObject)}");
                }
        }
        foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine($"CAM {c.name} far={c.farClipPlane} ativo={c.gameObject.activeInHierarchy}");
        sb.AppendLine($"fog={RenderSettings.fog} modo={RenderSettings.fogMode} dens={RenderSettings.fogDensity} ini={RenderSettings.fogStartDistance} fim={RenderSettings.fogEndDistance}");
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; sb.AppendLine("pipeline " + (urp ? urp.name : "nenhum"));
        return sb.ToString();
    }
}

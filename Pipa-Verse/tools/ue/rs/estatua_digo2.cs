// [Arena Reelo, 05/10/2026] Estatua do Digo com 50 m (o dobro), atras da Entrada Norte da Arena, um pouco para a direita (leste):
// (2a versao, pedido 'mais pra frente') pedestal centrado em x 373, comecando em z 108 (logo atras da Plataforma_Fundo), base no chao 3,15; desliga plantas dentro do pedestal.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var e = GameObject.Find("ReeloCityBairros/Bairro_Arena/Estatua_Digo"); var mf = e.GetComponentInChildren<MeshFilter>();
        
        System.Func<(Vector3 mn, Vector3 mx, Vector3 pmn, Vector3 pmx)> medir = () => {
            var T = mf.transform.localToWorldMatrix; var V = mf.sharedMesh.vertices.Select(v => T.MultiplyPoint3x4(v)).ToArray();
            float y0 = V.Min(v => v.y), y1 = V.Max(v => v.y); var P = V.Where(v => v.y < y0 + 0.08f * (y1 - y0)).ToArray();
            return (new Vector3(V.Min(v => v.x), y0, V.Min(v => v.z)), new Vector3(V.Max(v => v.x), y1, V.Max(v => v.z)), new Vector3(P.Min(v => v.x), y0, P.Min(v => v.z)), new Vector3(P.Max(v => v.x), y0, P.Max(v => v.z)));
        };
        e.transform.localScale *= 0.85f;                                  // 3a versao: 'diminui um pouco' (50 -> 42,5 m)
        var m = medir();
        e.transform.position += new Vector3(372f - (m.pmn.x + m.pmx.x) * 0.5f, 3.15f - m.mn.y, 108f - m.pmn.z);
        var sb = new System.Text.StringBuilder();
        var arena = GameObject.Find("ReeloCityBairros/Bairro_Arena");
        foreach (var t in arena.GetComponentsInChildren<Transform>(true)) if (t.name == "Palmeira_071" || t.name == "Poste_24" || t.name == "Poste_25") { t.gameObject.SetActive(true); sb.Append("religado " + t.name + "; "); }
        var m2 = medir(); int nd = 0;
        foreach (var r in arena.GetComponentsInChildren<Renderer>(true)) {
            if (!r.name.StartsWith("Planta_") && !r.name.StartsWith("Canteiro")) continue; r.gameObject.SetActive(true); var c = r.bounds.center;
            if (c.x > m2.pmn.x && c.x < m2.pmx.x && c.z > m2.pmn.z && c.z < m2.pmx.z) { r.gameObject.SetActive(false); nd++; }
        }
        sb.Append($"canteiros/plantas desligados dentro do pedestal: {nd}; ");
        m = medir();
        EditorSceneManager.MarkSceneDirty(e.scene); EditorSceneManager.SaveScene(e.scene);
        return $"{sb}estatua min={m.mn:F1} max={m.mx:F1} pedestal x {m.pmn.x:F1}..{m.pmx.x:F1} z {m.pmn.z:F1}..{m.pmx.z:F1}; cena salva";
    }
}

// [Reelo City -> Unity, 05/10/2026] Depois do importar_reelo.cs: TROCA o mapa. Apaga da cena o mapa antigo (Eduardo: "nao precisa manter o mapa antigo")
// Fica so o que nao e mapa: carros/arvores-prefab (ModelosCenario), NPCs (Moradores), Jogador, Jogo, camera, Pontos, Sol, Navegacao,
// Interiores e a jogabilidade das escadas (EscadasLaje/Ferro/Mao). A Vila agora vem do mapa novo (ReeloCityBairros/Bairro_Vila), mesmas posicoes.
// Apagados: ReeloCity (pecas antigas + Panorama), CenarioBlender (Vila antiga + morro), ChaoIrregular, Vasos, EscadasBlender, MataEncosta,
// Colisao (cuboides antigos) e ColisaoCamera (malha antiga na camada SoCamera). Backup: Backups/cena_antes_reelo_city_0510/ReeloCity.unity
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq;
public static class Script {
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: editor em Play";
        var cena = SceneManager.GetActiveScene(); if (!cena.path.EndsWith("ReeloCity.unity")) return "ERRO: cena ativa " + cena.path;
        var sb = new System.Text.StringBuilder(); var raizes = cena.GetRootGameObjects();
        GameObject R(string n) => cena.GetRootGameObjects().FirstOrDefault(r => r.name == n);
        if (R("ReeloCityBairros") == null) return "ERRO: ReeloCityBairros nao existe (rodar importar_reelo.cs antes)";
        void Apaga(GameObject g, string nome) {
            if (g == null) { sb.AppendLine("nao achei " + nome); return; }
            int nr = g.GetComponentsInChildren<Renderer>(true).Length; Object.DestroyImmediate(g); sb.AppendLine($"apagado {nome} ({nr} renderers)");
        }
        var rc = R("ReeloCity");
        if (rc != null && rc.GetComponents<Component>().Length > 1) { foreach (Transform f in rc.transform.Cast<Transform>().ToList()) Object.DestroyImmediate(f.gameObject); sb.AppendLine("ReeloCity: filhos apagados (raiz tem componentes, ficou)"); }
        else Apaga(rc, "ReeloCity (pecas antigas + Panorama)");
        foreach (var n in new[] { "ChaoIrregular", "Vasos", "EscadasBlender", "MataEncosta", "CenarioBlender", "Colisao", "ColisaoCamera" }) Apaga(R(n), n);
        EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
        sb.AppendLine("cena salva " + cena.path + "; raizes: " + string.Join(", ", cena.GetRootGameObjects().Select(r => r.name)));
        return sb.ToString();
    }
}

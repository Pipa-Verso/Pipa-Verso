// [17/10/2026] Lei "substituído = apagado": apaga os carros com marca que ficaram só desligados depois da troca pelos sem marca
// (estacionados_sem_marca.cs): modelos antigos desligados em ModelosCenario/carro_*, os 6 prefabs em _Desligados e os
// .gltf/texturas/malhas de Cenario/<carro> (referências conferidas antes: só a cena, nos objetos que saem). Backup da cena em Backups.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
    static readonly string[] VELHOS = { "fusca", "voyage", "chevette", "suv", "onibus", "caminhao" };
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var cena = EditorSceneManager.GetActiveScene();
        if (cena.name != "ReeloCity") return "cena ativa não é ReeloCity: " + cena.name;
        if (cena.isDirty) return "CENA COM ALTERAÇÕES NÃO SALVAS (outra sessão?) — não mexi";
        var sb = new System.Text.StringBuilder();
        var mc = GameObject.Find("ModelosCenario"); if (mc == null) return "sem ModelosCenario";
        foreach (var v in VELHOS) {
            var c = mc.transform.Find("carro_" + v); if (c == null) { sb.Append($"carro_{v}: não achei; "); continue; }
            var velho = c.Find(v);
            if (velho == null || velho.gameObject.activeSelf || c.Find("sem_marca") == null) { sb.Append($"carro_{v}: pulado (antigo ativo ou sem o novo); "); continue; }
            Object.DestroyImmediate(velho.gameObject); sb.Append($"carro_{v}/{v} apagado; ");
        }
        EditorSceneManager.MarkSceneDirty(cena); sb.Append("\ncena salva: " + EditorSceneManager.SaveScene(cena) + "\n");
        foreach (var p in new[] { "Assets/PipaVerse/_Desligados/Povoamento_Carros_com_marca", "Assets/PipaVerse/Cenario/_estatico/carro_fusca" }
                 .Concat(VELHOS.Select(v => "Assets/PipaVerse/Cenario/" + v)))
            sb.Append(p + ": " + (AssetDatabase.DeleteAsset(p) ? "apagado" : "FALHOU") + "\n");
        if (AssetDatabase.FindAssets("", new[] { "Assets/PipaVerse/_Desligados" }).Length == 0) sb.Append("_Desligados vazio: " + AssetDatabase.DeleteAsset("Assets/PipaVerse/_Desligados") + "\n");
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }
}

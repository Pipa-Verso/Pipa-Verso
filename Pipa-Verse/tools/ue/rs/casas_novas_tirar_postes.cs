// [17/10/2026] Casas novas — apaga os 4 postes de rua que estavam escondidos dentro das casas antigas e o trecho de fio
// Fios_LN_031_033 que atravessa o Predio1 (achados por casas_novas_postes.cs). Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cidade = GameObject.Find("ReeloCityBairros");
    string[] nomes = { "Poste_Rua_Lateral_Oeste_005", "Poste_Rua_Vila_Norte_001", "Poste_Rua_Vila_Norte_002", "Poste_Rua_Vila_Norte_003", "Fios_LN_031_033" };
    int n = 0;
    foreach (var t in cidade.GetComponentsInChildren<Transform>(true).Where(t => nomes.Contains(t.name)).ToList()) { Object.DestroyImmediate(t.gameObject); n++; }
    var cena = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena);
    return $"apagados {n}; cena salva";
} }

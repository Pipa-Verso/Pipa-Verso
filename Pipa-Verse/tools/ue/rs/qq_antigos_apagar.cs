using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// QQ 07/11/2026 (Eduardo aprovou): apaga a raiz Interiores_Antigos da ReeloCity e salva a cena. Só fora do Play, com a cena limpa.
public static class Script
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
        var cena = SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
        if (!cena.IsValid() || !cena.isLoaded) return "ERRO: ReeloCity não está aberta";
        if (cena.isDirty) return "ERRO: cena com mudanças não salvas de outra pessoa — não salvo por cima";
        var raiz = cena.GetRootGameObjects().FirstOrDefault(g => g.name == "Interiores_Antigos");
        if (raiz == null) return "Interiores_Antigos já não existe";
        int n = raiz.GetComponentsInChildren<Transform>(true).Length;
        Object.DestroyImmediate(raiz);
        EditorSceneManager.MarkSceneDirty(cena);
        bool ok = EditorSceneManager.SaveScene(cena);
        return $"apagado Interiores_Antigos ({n} objetos); salva={ok}; raízes agora: {cena.rootCount}";
    }
}

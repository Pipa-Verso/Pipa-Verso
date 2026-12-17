// Item 4 (02/12/2026): depois de apagar o quarto antigo pelo texto da cena, reimporta e reabre a ReeloCity (como o editor estava),
// conferindo que ela abre e que Interiores/Interior_casa/cena só tem a garagem, a parede e a porta. Não grava nada.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class Script
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
        AssetDatabase.ImportAsset("Assets/PipaVerse/Cenas/ReeloCity.unity", ImportAssetOptions.ForceUpdate);
        var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
        var raiz = GameObject.Find("Interiores");
        var cena = raiz != null ? raiz.transform.Find("Interior_casa/cena") : null;
        if (cena == null) return "ERRO: Interior_casa/cena não achado";
        int garagem = 0, outros = 0; string nomes = "";
        foreach (Transform t in cena) { if (t.name.StartsWith("Garagem_")) garagem++; else { outros++; nomes += t.name + " "; } }
        return $"cena={c.path} carregada={c.isLoaded} suja={c.isDirty} | Interior_casa/cena: {garagem} Garagem_* + {outros} outros ({nomes})";
    }
}

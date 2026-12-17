using UnityEngine;
// Modo de edição: grama do mundo com o relevo limitado dentro da cidade (12 cm) e junto das construções (2 cm); morro só fora.
public static class Script
{
    public static string Run()
    {
        var a = PipaVerse.Editor.ChaoIrregular.Regerar("grama_obj2", null, true);
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        return a;
    }
}

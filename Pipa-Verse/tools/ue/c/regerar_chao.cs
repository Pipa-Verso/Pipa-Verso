using UnityEngine;
// Modo de edição: refaz a grama do mundo a partir da grade original (desfaz o achatamento) e o campinho entre 0,5 e 2,5 cm
// acima do piso de pedra do terraço (abaixo do plano das linhas a 3 cm).
public static class Script
{
    public static string Run()
    {
        var a = PipaVerse.Editor.ChaoIrregular.Regerar("grama_obj2");
        var b = PipaVerse.Editor.ChaoIrregular.Regerar("grama_obj12", new Vector2(0.005f, 0.025f));
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
        return a + b;
    }
}

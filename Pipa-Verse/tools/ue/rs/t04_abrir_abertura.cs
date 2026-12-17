// Item 4 (02/12/2026): tira a ReeloCity do editor (abre a cena leve Abertura) antes de editar o texto da cidade, para o editor
// não segurar a versão antiga. Recusa se houver cena suja (não descarta trabalho de ninguém) ou se estiver em Play.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class Script
{
    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
        for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "ERRO: cena suja " + SceneManager.GetSceneAt(i).path;
        EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
        return "ok: " + SceneManager.GetActiveScene().path;
    }
}

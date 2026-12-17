// 02/12/2026 (item 09, skate 180): só fora do Play — reimporta os scripts alterados para o editor compilar. Não salva cena.
public static class Script
{
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "EM PLAY - nada feito";
        UnityEditor.AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/Skate.cs", UnityEditor.ImportAssetOptions.ForceUpdate);
        UnityEditor.AssetDatabase.Refresh();
        return "refresh pedido; compilando=" + UnityEditor.EditorApplication.isCompiling;
    }
}

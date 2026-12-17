// 02/12/2026 (item 08, provocações a pé): só fora do Play — importa os arquivos novos/alterados para o editor compilar. Não salva cena.
public static class Script
{
    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "EM PLAY - nada feito";
        UnityEditor.AssetDatabase.Refresh();
        string[] s = { "Historia/RodaApe.cs", "JogoManobras.cs", "Jogo.cs", "Jogador.cs", "Mundo/VidaNpc.cs", "Demo/InventarioManobrasBag.cs", "Demo/Inventario.cs" };
        foreach (var f in s) UnityEditor.AssetDatabase.ImportAsset("Assets/PipaVerse/Scripts/" + f, UnityEditor.ImportAssetOptions.ForceUpdate);
        return "refresh pedido; compilando=" + UnityEditor.EditorApplication.isCompiling;
    }
}

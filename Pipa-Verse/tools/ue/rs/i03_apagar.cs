// 02/12/2026 (lote 01/12, ITEM 03): apaga as malhas O12A/O12J de CHÃO que o i03_chao_col.cs substituiu pela malha exata do
// visual (lei "substituído = apagado"). Lista: 03_buracos_chao/novos_sem_uso.txt (sem uso na ReeloCity depois do aplicar; grep sem
// referência em Cenas/prefabs/assets fora de Gerado/Otimizado). Recusa em Play/compilando.
using System.IO; using System.Linq; using UnityEditor;
public static class Script
{
    public static string Run()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: em Play/compilando";
        var l = File.ReadAllLines("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/03_buracos_chao/" + (File.Exists("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/03_buracos_chao/apagar_lista.txt") ? File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-01/03_buracos_chao/apagar_lista.txt").Trim() : "novos_sem_uso.txt")).Select(x => x.Trim()).Where(x => x.StartsWith("Assets/PipaVerse/Otimizado/ColisaoO12")).ToList();
        int ok = 0; var falhou = "";
        foreach (var p in l) { if (AssetDatabase.DeleteAsset(p)) ok++; else falhou += p + "; "; }
        return $"apagadas {ok} de {l.Count}" + (falhou.Length > 0 ? " | FALHOU: " + falhou : "");
    }
}

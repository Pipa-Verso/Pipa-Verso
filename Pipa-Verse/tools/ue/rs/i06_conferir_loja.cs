// Item 06 (02/12/2026): reimporta o Catalogo.asset (precoLoja das peças do espelho, gravado em disco pelo aplicar_loja.py) e
// confere no editor, sem Play: toda peça de roupa que o Aleatório sorteia (noCatalogo, camisa/moletom/jaqueta, calça/bermuda/saia,
// sapato) tem precoLoja > 0 — ou seja, entra na Reelo Wear por EstadoDemo.AdicionarPecasAvatar. Só lê; não grava nada.
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class Script
{
    public static string Run()
    {
        if (EditorApplication.isPlaying) return "ABORTADO: editor em Play";
        const string caminho = "Assets/PipaVerse/Resources/AvatarProprio/Catalogo.asset";
        AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate);
        var cat = AssetDatabase.LoadAssetAtPath<PipaVerse.AvatarProprio.CatalogoAvatar>(caminho);
        if (cat == null) return "ERRO: Catalogo.asset não carregou";
        var grupos = new[] { "Shirt", "Hoodie", "Jacket", "Pants", "Shorts", "Skirt", "Shoes" };
        var sorteaveis = cat.entradas.Where(e => e != null && e.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa && e.noCatalogo && grupos.Contains(e.categoria)).ToList();
        var fora = sorteaveis.Where(e => e.precoLoja <= 0).Select(e => e.id).ToList();
        var porPreco = string.Join(" ", sorteaveis.GroupBy(e => e.precoLoja).OrderBy(g => g.Key).Select(g => g.Key + "x" + g.Count()));
        return $"sorteaveis={sorteaveis.Count} fora_da_loja={fora.Count} precos[{porPreco}] dirty={EditorUtility.IsDirty(cat)}" +
               (fora.Count > 0 ? " FORA: " + string.Join(", ", fora.Take(10)) : "");
    }
}

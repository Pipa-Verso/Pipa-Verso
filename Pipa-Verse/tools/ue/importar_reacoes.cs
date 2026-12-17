PipaVerse.Editor.ImportarClipesGenies.Importar();
var sb = new System.Text.StringBuilder();
foreach (var n in new[] { "reacao_cambalear", "reacao_cair", "reacao_levantar" })
{
    var c = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AnimationClip>("Assets/PipaVerse/Resources/AnimacoesJogadorGenies/" + n + ".anim");
    sb.Append(n + (c != null ? $" humano={c.humanMotion} dur={c.length:F2}" : " FALTA") + " | ");
}
return sb.ToString();

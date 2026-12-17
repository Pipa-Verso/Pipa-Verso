using UnityEngine;
public static class Script
{
    public static string Run()
    {
        PipaVerse.Editor.ImportarClipesGenies.Importar();
        var r = "";
        foreach (var c in Resources.LoadAll<AnimationClip>("AnimacoesJogadorGenies"))
            r += c.name + (c.humanMotion ? "" : "(NAO-HUMANO)") + " " + c.length.ToString("0.00") + "s; ";
        return r;
    }
}

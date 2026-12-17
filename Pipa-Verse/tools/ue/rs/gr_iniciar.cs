// 10/11/2026: teste do guarda-roupa do quarto do Prólogo em Play no editor (TesteGuardaRoupa, sem gravar o save)
using UnityEngine;
public static class Script
{
    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        var go = new GameObject("TesteGuardaRoupa");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<PipaVerse.TesteGuardaRoupa>();
        return "teste do guarda-roupa iniciado";
    }
}

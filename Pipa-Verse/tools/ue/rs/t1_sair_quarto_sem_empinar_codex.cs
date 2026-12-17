using System.Collections;
using System.Reflection;
using UnityEngine;

public static class Script
{
    public static string Run()
    {
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (jogo == null || jogo.gameObject.scene.name != PipaVerse.Demo.TelaAbertura.QUARTO)
            return "abortado: Jogo não está no Quarto";
        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        var metodo = typeof(PipaVerse.Jogo).GetMethod("IrParaCidadeDoQuarto", BindingFlags.Instance | BindingFlags.NonPublic);
        if (metodo == null) return "abortado: saída do Quarto indisponível";
        var rotina = metodo.Invoke(jogo, new object[] { PipaVerse.Demo.TelaAbertura.Escolha.SaiuDoQuarto }) as IEnumerator;
        if (rotina == null) return "abortado: rotina de saída não criada";
        jogo.StartCoroutine(rotina);
        return "saída pela rotina normal da porta iniciada; nenhuma ação de pipa executada";
    }
}

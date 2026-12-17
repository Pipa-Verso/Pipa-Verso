using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class Script
{
    public static string Run()
    {
        const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var b = new StringBuilder();
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return $"scene={SceneManager.GetActiveScene().name}; Jogo=null";
        var t = typeof(PipaVerse.Jogo);
        var player = (PipaVerse.Jogador)t.GetField("jogador", f).GetValue(j);
        var own = (PipaVerse.Pipa)t.GetField("pipa", f).GetValue(j);
        var mission = t.GetField("missao", f).GetValue(j);
        b.Append($"scene={SceneManager.GetActiveScene().name}; SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}; player={player.Posicao}; kite={own.state}/{own.lineLength:F1}; mission={mission?.GetType().Name}; ");
        if (mission != null)
        {
            var field = mission.GetType().GetField("praca_", f);
            var list = field?.GetValue(mission) as IList;
            b.Append($"children={list?.Count ?? -1}; ");
            if (list != null) foreach (var e in list)
            {
                var k = (PipaVerse.Pipa)e.GetType().GetField("kite").GetValue(e);
                if (k != null && k.state == PipaVerse.EstadoPipa.Voando) b.Append($"[{k.owner}:Voando,L{k.lineLength:F1},P{k.position}]");
            }
        }
        return b.ToString();
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Reflection;
using System.Text;

public static class Script
{
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return "Jogo=null; read-only; no controls changed";
        var playerPipa = typeof(PipaVerse.Jogo).GetField("pipa", F)?.GetValue(j) as PipaVerse.Pipa;
        var mf = typeof(PipaVerse.Jogo).GetField("missao", F);
        var mission = mf?.GetValue(j);
        var list = mission?.GetType().GetField("praca_", F)?.GetValue(mission) as IList;
        if (list == null) return "mission/praca_=null; read-only; no controls changed";
        var building = mission.GetType().GetProperty("MontandoMundo", F)?.GetValue(mission);
        var created = mission.GetType().GetProperty("CriancasCriadas", F)?.GetValue(mission);
        int total = 0, flying = 0, enoughLine = 0, activeScene = 0, eligible = 0;
        var b = new StringBuilder();
        foreach (var e in list)
        {
            if (e == null) continue;
            var et = e.GetType();
            var k = et.GetField("kite", F)?.GetValue(e) as PipaVerse.Pipa;
            if (k == null) continue;
            total++;
            bool fly = k.state == PipaVerse.EstadoPipa.Voando;
            bool len = k.lineLength >= 15f;
            var root = typeof(PipaVerse.Pipa).GetField("raiz", F)?.GetValue(k) as GameObject;
            bool scene = root != null && root.scene == SceneManager.GetActiveScene();
            if (fly) flying++;
            if (len) enoughLine++;
            if (scene) activeScene++;
            if (fly && len && scene && k.canCutLines) eligible++;
            string name = et.GetField("nome", F)?.GetValue(e) as string ?? "?";
            string group = et.GetField("grupo", F)?.GetValue(e)?.ToString() ?? "?";
            b.AppendLine($"{name}: state={k.state}; line={k.lineLength:F1}; scene={scene}; canCut={k.canCutLines}; group={group}; stopped={et.GetField("parada", F)?.GetValue(e)}");
        }
        return $"scene={SceneManager.GetActiveScene().name}; noQuarto={j.GetType().GetProperty("NoQuarto", F)?.GetValue(j)}; playerKite={playerPipa?.state}; playerLine={playerPipa?.lineLength:F1}; worldBuilding={building}; childrenCreated={created}; pracaTotal={total}; flying={flying}; line>=15={enoughLine}; activeScene={activeScene}; eligibleCutPairTargets={eligible}; read-only";
    }
}

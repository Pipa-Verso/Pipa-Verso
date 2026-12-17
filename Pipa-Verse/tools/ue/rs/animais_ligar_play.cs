// Em Play: cria os cães agora (mesmo componente que o Jogo.Start adiciona).
using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var t = System.Type.GetType("PipaVerse.AnimaisCidade, Assembly-CSharp");
        foreach (var velho in Object.FindObjectsByType(t, FindObjectsSortMode.None)) Object.Destroy(velho);
        var g = GameObject.Find("AnimaisCidade"); if (g) Object.Destroy(g);
        var lista = (System.Collections.IList)t.GetField("caes").GetValue(null); lista.Clear();
        new GameObject("AnimaisCidade_boot").AddComponent(t);
        return "ok";
    }
}

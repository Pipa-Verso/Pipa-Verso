using UnityEngine; using System.Reflection;
// Atalho de teste: missão 2 ativa, jogador no topo da T3 ao lado da pipa, resgata (E).
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var pp = GameObject.Find("PipaPresa_Missao2"); if (pp == null) return "sem pipa (fase " + m.fase + ")";
    m.jogador.Teleportar(pp.transform.position + new Vector3(0, 0.2f, -1.5f));
    typeof(PipaVerse.Demo.Missao).GetMethod("ResgatouPipa", F).Invoke(m, null);
    return "fase=" + m.fase;
} }

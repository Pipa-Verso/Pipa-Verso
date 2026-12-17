using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using PipaVerse;
using PipaVerse.Demo;

// Play: reinicia a missão (intro) e grava, por 25 s, a cada 0,25 s, o que o Digo faz: animação, velocidade do agente,
// distância ao destino, se está no NavMesh. Serve para pegar "correndo parado" e afins. Resultado em digo_monitor.txt.
public static class Script
{
    public static string Run()
    {
        var jogo = Object.FindFirstObjectByType<Jogo>();
        var missao = Object.FindFirstObjectByType<Missao>();
        var go = new GameObject("MonitorDigo");
        var m = go.AddComponent<MonitorDigo>();
        m.missao = missao;
        missao.Iniciar();
        return "monitor iniciado";
    }
}

public class MonitorDigo : MonoBehaviour
{
    public Missao missao;
    readonly StringBuilder sb = new StringBuilder();
    float t, prox;
    PersonagemMovel digo; Personagem p; NavMeshAgent ag;
    string ultimo = "";
    void Update()
    {
        t += Time.deltaTime;
        if (digo == null)
        {
            digo = (PersonagemMovel)typeof(Missao).GetField("digo", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(missao);
            p = (Personagem)typeof(Missao).GetField("digoP", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(missao);
            ag = digo != null ? digo.agente : null;
            if (digo == null) return;
        }
        if (t < prox) return;
        prox = t + 0.25f;
        var v = ag != null ? ag.velocity : Vector3.zero;
        string linha = $"t={t:F2} anim={p.Animacao} vel={new Vector2(v.x, v.z).magnitude:F2} navmesh={(ag != null && ag.isOnNavMesh)} parado={(ag != null && ag.isStopped)} restante={(ag != null && ag.hasPath ? ag.remainingDistance : -1f):F2} pos={digo.transform.position:F1} trava={digo.travaAnim} ocupado={p.Ocupado} fase={typeof(Missao).GetField("fase", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(missao)}";
        // marca o problema: animação de andar/correr com o agente parado
        bool andando = p.Animacao == "andar" || p.Animacao == "correr" || p.Animacao.StartsWith("escada");
        if (andando && new Vector2(v.x, v.z).magnitude < 0.1f) linha += "  <<< ANDANDO PARADO";
        sb.AppendLine(linha);
        if (t > 25f)
        {
            File.WriteAllText(Path.GetFullPath("../production/qa/evidence/cena-2026-09-30/digo_monitor.txt"), sb.ToString());
            Destroy(gameObject);
        }
    }
}

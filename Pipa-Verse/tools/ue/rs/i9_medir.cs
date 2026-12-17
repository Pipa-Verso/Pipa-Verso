// 11/11/2026 (item 9): mede o quarto da criança do Prólogo em Play — pontos de E (posição, alcance, ligado), caixas dos
// móveis (caderno, mesa, banquinho, espelho, guarda-roupa) e um mapa do chão: em cada ponto livre para a cápsula do jogador,
// qual ponto de E o E pega (o mesmo Interativos.MaisProximo do jogo). Saída também em tools/agentes_2026-11-11/item9_medir.txt.
using System.Text;
using UnityEngine;
public static class Script
{
    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var sb = new StringBuilder();
        var raiz = GameObject.Find("Interiores");
        var sala = raiz != null ? raiz.transform.Find("Interior_prologo_crianca") : null;
        if (sala == null || !sala.gameObject.activeInHierarchy) return "quarto da criança não está ativo";
        float y0 = sala.position.y;
        sb.AppendLine($"sala {sala.position:F2}");
        foreach (var i in PipaVerse.Demo.Interativo.Todos)
            if (i != null) sb.AppendLine($"E {i.name} pos {i.transform.position:F2} alcance {i.alcance:F2} ativo {i.ativo} rótulo '{i.rotulo}'");
        foreach (var n in new[] { "Caderno_Capa", "Mesa_Tampo", "Banquinho", "Espelho", "GuardaRoupa_Divisao", "Porta" })
        {
            Transform t = null;
            foreach (var x in sala.GetComponentsInChildren<Transform>(true)) if (x.name == n) { t = x; break; }
            if (t == null) { sb.AppendLine($"{n}: não existe"); continue; }
            var r = t.GetComponent<Renderer>();
            var c = t.GetComponent<Collider>();
            sb.AppendLine($"{n}: pos {t.position:F2} caixa {(r != null ? "centro " + r.bounds.center.ToString("F2") + " tam " + r.bounds.size.ToString("F2") : "-")} colisor {(c != null ? c.GetType().Name + " " + c.enabled : "nenhum")}");
        }
        var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        if (jog != null)
        {
            var p = PipaVerse.Demo.Interativos.MaisProximo(jog.Posicao);
            sb.AppendLine($"jogador {jog.Posicao:F2} -> E pega {(p != null ? p.name + " '" + p.rotulo + "'" : "nada")}");
        }
        // mapa do chão (x de -2.4 a 0.4, z de -3.6 a -1.0 em coordenadas da sala, passo 0,1 m)
        // # = a cápsula não cabe | . = nada | C caderno | G guarda-roupa | S espelho | P porta | ? outro
        var cc = jog != null ? jog.GetComponent<CharacterController>() : null;
        if (cc != null) cc.enabled = false;
        sb.AppendLine("mapa (linhas = z da sala, de -3.6 a -1.0; colunas = x de -2.4 a 0.4):");
        for (float lz = -3.6f; lz <= -0.99f; lz += 0.1f)
        {
            var linha = new StringBuilder($"z {lz,5:F1} ");
            for (float lx = -2.4f; lx <= 0.41f; lx += 0.1f)
            {
                var pe = new Vector3(sala.position.x + lx, y0 + 0.02f, sala.position.z + lz);
                bool livre = !Physics.CheckCapsule(pe + Vector3.up * 0.34f, pe + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore);
                if (!livre) { linha.Append('#'); continue; }
                var m = PipaVerse.Demo.Interativos.MaisProximo(pe);
                char ch = '.';
                if (m != null)
                {
                    if (m.name.Contains("Caderno")) ch = 'C';
                    else if (m.name.Contains("GuardaRoupa")) ch = 'G';
                    else if (m.name.Contains("Espelho")) ch = 'S';
                    else if (m.name.Contains("Porta")) ch = 'P';
                    else ch = '?';
                }
                linha.Append(ch);
            }
            sb.AppendLine(linha.ToString());
        }
        if (cc != null) cc.enabled = true;
        var s = sb.ToString();
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-11/item9_medir.txt", s, Encoding.UTF8);
        return s;
    }
}

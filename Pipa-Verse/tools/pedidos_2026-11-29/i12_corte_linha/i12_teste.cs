using UnityEngine;
// i12 (29/11/2026): teste de LÓGICA do corte da linha no CombateLinha — modo de edição (recusa em Play), pipas sintéticas paradas
// (linha reta mão → pipa, a mesma técnica do t25_logica.cs / t4_corte_novo.cs). Não abre cena, não grava nada. Rodar (opcional, com
// o editor aberto e fora do Play): bash tools/rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-29/i12_corte_linha/i12_teste.cs"
// O caso do vídeo do Eduardo: pipa do jogador BAIXA (5 m acima da mão, 33 m de linha) cruzando a linha de um empinador cuja pipa
// está 43,5 m mais alta (perto da mão dele).
public static class Script
{
    const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
    static readonly System.Collections.Generic.List<PipaVerse.Pipa> criadas = new System.Collections.Generic.List<PipaVerse.Pipa>();
    static int falhas;

    static PipaVerse.Pipa K(string nome, Vector3 a, Vector3 b, bool leve)
    {
        var p = new PipaVerse.Pipa(null, Color.white) { state = PipaVerse.EstadoPipa.Voando, position = b, slack = false, taut = 1f, owner = nome, leve = leve, canCutLines = true, canBeCut = true };
        p.requiresActivePull = !leve;   // o jogador é requiresActivePull (Missao.cs:229)
        Linha(p, a, b);
        criadas.Add(p); return p;
    }
    static void Linha(PipaVerse.Pipa p, Vector3 a, Vector3 b)
    {
        var pts = (Vector3[])typeof(PipaVerse.Pipa).GetField("linePts", F).GetValue(p);
        for (int i = 0; i < pts.Length; i++) pts[i] = Vector3.Lerp(a, b, i / (float)(pts.Length - 1));
        p.position = b; typeof(PipaVerse.Pipa).GetField("anchor", F).SetValue(p, a);
        p.lineLength = Vector3.Distance(a, b);
    }
    static void Limpar()
    {
        foreach (var p in criadas) { try { p.Destruir(); } catch { } var r = typeof(PipaVerse.Pipa).GetField("raiz", F).GetValue(p) as GameObject; if (r != null) Object.DestroyImmediate(r); }
        criadas.Clear();
    }

    // jogador: mão (0; 1,5; 0) -> pipa (0; 6,5; 33). Cruzamento C = meio da linha dele = (0; 4; 16,5).
    // empinador: mão (-1; 1,5; 15,5) -> passa por C -> pipa a 50 m de altura (18,4; 50; 34,9).
    static readonly Vector3 MJ = new Vector3(0f, 1.5f, 0f), PJ = new Vector3(0f, 6.5f, 33f), C = new Vector3(0f, 4f, 16.5f), MN = new Vector3(-1f, 1.5f, 15.5f);
    static Vector3 PN => MN + (C - MN) * ((50f - MN.y) / (C.y - MN.y));
    static Vector3 Normal => Vector3.Cross(PJ - MJ, PN - MN).normalized;

    static string Rodar(string nome, float desloc0, float desloc1, float seg, PipaVerse.AjustesCorteLinha aj, bool esperaCorte)
    {
        var jog = K("Voce", MJ, PJ, false);
        var npc = K("Luna", MN + Normal * desloc0, PN + Normal * desloc0, true);
        var ks = new[] { jog, npc };
        var c = new PipaVerse.CombateLinha { ajustes = aj };
        const float dt = 1f / 60f;   // o passo fixo do jogo (Jogo.FIXED_DT)
        int n = Mathf.RoundToInt(seg / dt), cortes = 0, contatos = 0; float primeiro = -1f; string quem = "";
        int sons0 = PipaVerse.Audio.SomLinhaCortando.Pedidos;
        for (int i = 0; i < n; i++)
        {
            if (i == 1 && desloc1 != desloc0 && npc.Active) Linha(npc, MN + Normal * desloc1, PN + Normal * desloc1);   // a linha pulou para o outro lado em 1 passo
            foreach (var ev in c.Update(dt, ks))
            {
                if (!ev.corte || ev.loser == null) continue;
                cortes++;
                if (primeiro < 0f) primeiro = (i + 1) * dt;
                quem += $" [{(i + 1) * dt:F2}s cortada={ev.loser.owner} por={ev.winner.owner} forcado={ev.forcado}]";
            }
            if (c.EmContato(jog)) contatos++;
        }
        int sons = PipaVerse.Audio.SomLinhaCortando.Pedidos - sons0;
        bool ok = esperaCorte ? cortes == 1 && sons >= 1 : cortes == 0;
        if (!ok) falhas++;
        string r = $"{(ok ? "OK   " : "FALHA")} {nome}: dif. altura das pipas={PipaVerse.CombateLinha.DifAltura(jog, npc):F1} m, exigirMesmaAlturaPipas={aj.exigirMesmaAlturaPipas} | "
                 + $"cortes={cortes} 1o_corte={(primeiro < 0 ? "NUNCA" : primeiro.ToString("F2") + "s")} passos_em_contato={contatos}/{n} sons={sons} saidas_por_altura={c.SaidasAltura}{quem}\n";
        Limpar();
        return r;
    }

    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "play=True: nao roda (teste de modo de edicao)";
        falhas = 0;
        var aj = PipaVerse.AjustesCorteLinha.Carregar();   // o json do jogo (Resources/ajustes_corte_linha.json)
        var antigo = PipaVerse.AjustesCorteLinha.Carregar(); antigo.exigirMesmaAlturaPipas = true;   // a regra de antes (T25 pelas pipas)
        string s = $"i12 json: tempoMaxCruzado={aj.tempoMaxCruzado} difAlturaCorte={aj.difAlturaCorte} exigirMesmaAlturaPipas={aj.exigirMesmaAlturaPipas}\n";
        try
        {
            s += Rodar("A cruzamento real em 3D (caso do video)", 0f, 0f, 8f, aj, true);
            s += Rodar("B separadas 2 m em profundidade (cruzam so na tela)", 2f, 2f, 8f, aj, false);
            s += Rodar("C passagem rapida: 0,5 m de um lado -> 0,5 m do outro em 1 passo (nunca a <= 0,3 m)", -0.5f, 0.5f, 8f, aj, true);
            s += Rodar("D controle = a regra antiga ligada (o defeito: cruzado e nunca corta)", 0f, 0f, 8f, antigo, false);
        }
        catch (System.Exception e) { falhas++; s += "EXCECAO " + e + "\n"; Limpar(); }
        return s + (falhas == 0 ? "RESULTADO: TUDO OK" : $"RESULTADO: {falhas} FALHA(S)");
    }
}

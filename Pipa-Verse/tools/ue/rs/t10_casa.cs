// 18/11/2026 (T10): no Play da cidade (save de teste, sem gravar): entra na casa do jogador, vai ao quarto e aperta o E do
// guarda-roupa duas vezes. Com um save que já escolheu o físico, o E tem que abrir SÓ AS ROUPAS e não pode existir o ponto do
// espelho. Fotos e medidas em production/qa/evidence/pedidos_2026-11-18b/t10_guarda_roupa/casa_*.
using System.Collections; using System.IO; using System.Reflection; using System.Text; using UnityEngine;
public static class Script
{
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t10_guarda_roupa";
    static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static StringBuilder sb; static string arq;
    static void L(string s) { sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} | {s}"); Debug.Log("[t10] " + s); File.WriteAllText(arq, sb.ToString(), Encoding.UTF8); }

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return "sem Jogo (rode db_entrar_cidade.cs antes)";
        Directory.CreateDirectory(PASTA); sb = new StringBuilder(); arq = PASTA + "/casa.txt";
        j.StartCoroutine(Teste(j));
        return "teste da casa iniciado";
    }

    static PipaVerse.Demo.Interativo Ponto(string nome)
    {
        var go = GameObject.Find("interativo_" + nome);
        return go != null ? go.GetComponent<PipaVerse.Demo.Interativo>() : null;
    }

    static IEnumerator Foto(string nome)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(PASTA + "/casa_" + nome + ".png");
        yield return new WaitForSecondsRealtime(0.8f);
    }

    static IEnumerator Teste(PipaVerse.Jogo j)
    {
        var T = typeof(PipaVerse.Jogo);
        var jog = (PipaVerse.Jogador)T.GetField("jogador", BF).GetValue(j);
        var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", BF).GetValue(j);
        L($"save de teste: nome {est.nome} | fisicoEscolhido {est.fisicoEscolhido} (migrado do save sem o campo)");
        T.GetMethod("EntrarInterior", BF).Invoke(j, new object[] { "casa" });
        yield return new WaitForSecondsRealtime(4f);
        var pq = Ponto("casa_porta_garagem");
        if (pq == null) { L("FALHA: sem a porta do quarto da casa"); yield break; }
        pq.aoInteragir?.Invoke();
        yield return new WaitForSecondsRealtime(4f);
        var gr = Ponto("casa_guarda_roupa"); var es = Ponto("casa_espelho");
        L($"no quarto da casa: guarda-roupa {(gr != null ? gr.transform.position.ToString("F2") + " rótulo '" + gr.rotulo + "'" : "NÃO EXISTE")} | ponto do espelho {(es != null ? "EXISTE (" + es.rotulo + ")" : "não existe")}");
        if (gr == null) { L("FALHA"); yield break; }
        var c = (PipaVerse.Demo.CriacaoGenies)T.GetField("criacaoGenies", BF).GetValue(j);
        int falhas = 0;
        for (int vez = 1; vez <= 2; vez++)
        {
            // de frente para o guarda-roupa, 0,7 m do ponto de E, do lado de dentro do quarto
            var p = gr.transform.position; var cam = Camera.main;
            var dentro = cam != null ? new Vector3(cam.transform.position.x - p.x, 0f, cam.transform.position.z - p.z) : Vector3.forward;
            if (dentro.sqrMagnitude < 1e-4f) dentro = Vector3.forward;
            jog.Teleportar(new Vector3(p.x, p.y - 0.3f, p.z) + dentro.normalized * 0.7f);
            jog.Virar(PipaVerse.Tri.YawDe(-dentro.normalized));
            yield return new WaitForSecondsRealtime(2f);
            var perto = PipaVerse.Demo.Interativos.MaisProximo(jog.Posicao);
            L($"{vez}ª ida: E pega {(perto != null ? perto.name + " ('" + perto.rotulo + "')" : "nada")}");
            yield return Foto($"{vez}_dica_E");
            (perto ?? gr).aoInteragir?.Invoke();
            yield return new WaitForSecondsRealtime(2.5f);
            bool roupas = c.EtapaDeRoupas, completa = c.EtapaCompleta, aberta = c.EtapaAberta;
            bool ok = aberta && roupas && !completa;
            if (!ok) falhas++;
            L($"{vez}ª ida: {(ok ? "OK" : "FALHA")} — abriu {(!aberta ? "nada" : completa ? "MENU ÚNICO (físico + roupas)" : roupas ? "SÓ ROUPAS" : "SÓ FÍSICO")} (aba {c.AbaAtual})");
            yield return Foto($"{vez}_aberto");
            c.TesteVoltar();
            yield return new WaitForSecondsRealtime(2f);
        }
        if (es != null) falhas++;
        L(falhas == 0 ? "CASA: PASSOU (2 de 2, sem ponto do espelho)" : $"CASA: FALHOU ({falhas})");
    }
}

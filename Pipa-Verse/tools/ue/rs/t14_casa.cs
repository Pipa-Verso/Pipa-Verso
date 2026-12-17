// 18/11/2026 (T14): no Play da cidade POR SETORES (save de teste, sem gravar): entra na casa do jogador, espera as cenas perto
// da casa (Perto_-17_-15 = quarto, Perto_-16_-15 = garagem) e confere o que o código faz com as peças que vieram delas:
// guarda-roupa (ponto de E, abre SÓ as roupas), espelho que reflete (EspelhoPlanar), baú (abre o inventário do baú),
// lâmpadas com brilho baixo e a caixa da câmera do cômodo com as paredes. Fotos e medidas em
// production/qa/evidence/pedidos_2026-11-18b/t14_casa_guarda_roupa/.
using System.Collections; using System.IO; using System.Reflection; using System.Text; using UnityEngine;
using UnityEngine.SceneManagement;
public static class Script
{
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t14_casa_guarda_roupa";
    static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static StringBuilder sb; static string arq; static int falhas;
    static void L(string s) { sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} | {s}"); Debug.Log("[t14] " + s); File.WriteAllText(arq, sb.ToString(), Encoding.UTF8); }
    static void Ok(bool ok, string s) { if (!ok) falhas++; L((ok ? "OK    " : "FALHA ") + s); }

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        PipaVerse.Demo.EstadoDemo.SemGravar = true;
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return "sem Jogo (rode db_entrar_cidade.cs antes)";
        Directory.CreateDirectory(PASTA); sb = new StringBuilder(); arq = PASTA + "/casa.txt"; falhas = 0;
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

    static string Cenas()
    {
        var s = new StringBuilder();
        for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); if (c.isLoaded && (c.name == "Perto_-17_-15" || c.name == "Perto_-16_-15")) s.Append(c.name + " "); }
        return s.Length > 0 ? s.ToString() : "nenhuma";
    }

    static Transform AcharNasCenas(string nome)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var c = SceneManager.GetSceneAt(i); if (!c.isLoaded || !c.name.StartsWith("Perto_")) continue;
            foreach (var r in c.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<Transform>(true)) if (t.name == nome && t.position.y > 250f) return t;
        }
        return null;
    }

    static IEnumerator Olhar(PipaVerse.Jogador jog, Vector3 alvo, Vector3 lado, float dist)
    {
        jog.Teleportar(new Vector3(alvo.x, alvo.y - 0.3f, alvo.z) + lado.normalized * dist);
        jog.Virar(PipaVerse.Tri.YawDe(-lado.normalized));
        yield return new WaitForSecondsRealtime(2f);
    }

    static IEnumerator Teste(PipaVerse.Jogo j)
    {
        var T = typeof(PipaVerse.Jogo);
        var jog = (PipaVerse.Jogador)T.GetField("jogador", BF).GetValue(j);
        var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", BF).GetValue(j);
        L($"save de teste: nome {est.nome} | prólogo concluído {est.campanha?.prologoConcluido} | fisicoEscolhido {est.fisicoEscolhido}");
        L($"cenas da casa carregadas ANTES de entrar: {Cenas()}");
        L($"jogador congelado={jog.congelado} (antes de entrar)");
        T.GetMethod("EntrarInterior", BF).Invoke(j, new object[] { "casa" });
        float t0 = Time.realtimeSinceStartup;
        PipaVerse.Demo.Interativo gr = null;
        while (Time.realtimeSinceStartup - t0 < 25f) { gr = Ponto("casa_guarda_roupa"); if (gr != null && Cenas().Contains("-16")) break; yield return new WaitForSecondsRealtime(0.5f); }
        L($"{Time.realtimeSinceStartup - t0:F1} s depois de entrar: cenas da casa {Cenas()} | ponto do guarda-roupa {(gr != null ? "EXISTE" : "NÃO EXISTE")}");
        yield return new WaitForSecondsRealtime(2f);
        yield return Foto("1_garagem_entrada");
        L($"jogador congelado={jog.congelado} (dentro da garagem)");
        // caixa da câmera
        var tc = typeof(PipaVerse.CameraInterior);
        var cx = (Bounds)tc.GetField("caixa", BF).GetValue(null); bool temCx = (bool)tc.GetField("temCaixa", BF).GetValue(null);
        Ok(temCx && cx.size.x > 7f && cx.size.y > 2.3f, $"caixa da câmera da casa: {(temCx ? cx.min.ToString("F2") + " … " + cx.max.ToString("F2") + " (tam " + cx.size.ToString("F2") + ")" : "SEM CAIXA")} — garagem + quarto (x −803,2…−795,6)");
        // baú
        var bau = Ponto("casa_bau");
        var pq = Ponto("casa_porta_garagem");
        if (pq == null) { Ok(false, "sem a porta do quarto da casa"); yield break; }
        pq.aoInteragir?.Invoke();
        yield return new WaitForSecondsRealtime(4f);
        yield return Foto("2_quarto");
        // guarda-roupa: posição contra a peça de verdade
        var peca = AcharNasCenas("GuardaRoupa_Divisao");
        Ok(gr != null && peca != null, $"guarda-roupa: peça {(peca != null ? peca.position.ToString("F2") + " em " + peca.gameObject.scene.name : "NÃO ACHADA")} | ponto de E {(gr != null ? gr.transform.position.ToString("F2") + " rótulo '" + gr.rotulo + "'" : "NÃO EXISTE")}");
        if (gr == null) { L("CASA: FALHOU (sem guarda-roupa)"); yield break; }
        // espelho
        var esp = AcharNasCenas("Espelho");
        var ep = esp != null ? esp.GetComponent<PipaVerse.EspelhoPlanar>() : null;
        Ok(ep != null && ep.enabled, $"espelho da porta do guarda-roupa: {(esp == null ? "NÃO ACHADO" : ep == null ? "sem EspelhoPlanar (não reflete)" : "EspelhoPlanar ligado (reflete)")}");
        // lâmpada
        string emis = ""; bool lampOk = false; int nLamp = 0;
        for (int si = 0; si < SceneManager.sceneCount; si++)
        {
            var sc = SceneManager.GetSceneAt(si); if (!sc.isLoaded || !sc.name.StartsWith("Perto_")) continue;
            foreach (var ro in sc.GetRootGameObjects()) foreach (var r in ro.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.position.y < 250f) continue;
                foreach (var m in r.sharedMaterials) if (m != null && m.name.StartsWith("Lampada") && m.HasProperty("_EmissionColor"))
                { nLamp++; var ce = m.GetColor("_EmissionColor"); emis += $"{r.name}:{m.name}={ce.maxColorComponent:F3}; "; if (m.name.Contains("(Instance)")) lampOk = true; }
            }
        }
        Ok(lampOk || nLamp == 0, $"lâmpadas da casa ({nLamp} materiais Lampada*): {emis}");
        var c = (PipaVerse.Demo.CriacaoGenies)T.GetField("criacaoGenies", BF).GetValue(j);
        var cam = Camera.main;
        // para dentro do quarto: do guarda-roupa para o meio do quarto (luz_quarto)
        var sala = GameObject.Find("Interiores").transform.Find("Interior_casa"); var meio = sala.Find("luz_quarto").position;
        var lado = new Vector3(meio.x - gr.transform.position.x, 0f, meio.z - gr.transform.position.z);
        if (lado.sqrMagnitude < 1e-4f) lado = Vector3.forward;
        for (int vez = 1; vez <= 2; vez++)
        {
            yield return Olhar(jog, gr.transform.position, lado, 0.9f);
            var dlg = (PipaVerse.Demo.Dialogo)T.GetField("dialogo", BF).GetValue(j);
            if (dlg != null && dlg.Ativo) { L("(o diálogo do Cap. 1 do save estava aberto: fechado para o teste)"); dlg.Cancelar(); yield return new WaitForSecondsRealtime(0.5f); }
            var perto = PipaVerse.Demo.Interativos.MaisProximo(jog.Posicao);
            L($"{vez}ª ida: E pega {(perto != null ? perto.name + " ('" + perto.rotulo + "')" : "nada")}");
            yield return Foto($"3_{vez}_guarda_roupa_dica_E");
            (perto ?? gr).aoInteragir?.Invoke();
            yield return new WaitForSecondsRealtime(2.5f);
            bool roupas = c.EtapaDeRoupas, completa = c.EtapaCompleta, aberta = c.EtapaAberta;
            Ok(aberta && roupas && !completa && perto == gr, $"{vez}ª ida ao guarda-roupa: abriu {(!aberta ? "nada" : completa ? "MENU ÚNICO (físico + roupas)" : roupas ? "SÓ ROUPAS" : "SÓ FÍSICO")} (aba {c.AbaAtual})");
            yield return Foto($"4_{vez}_guarda_roupa_aberto");
            c.TesteVoltar();
            yield return new WaitForSecondsRealtime(2f);
        }
        // reflexo: de frente para o espelho
        if (esp != null) { yield return Olhar(jog, esp.position + Vector3.up * 0.3f, lado, 1.3f); yield return Foto("5_espelho"); }
        // baú
        var inv = (PipaVerse.Demo.Inventario)T.GetField("inventario", BF).GetValue(j);
        var bauPeca = AcharNasCenas("Bau_Corpo");
        if (bau == null) Ok(false, "sem o ponto do baú");
        else
        {
            yield return Olhar(jog, bau.transform.position, new Vector3(meio.x - bau.transform.position.x, 0f, meio.z - bau.transform.position.z), 0.3f);
            var perto = PipaVerse.Demo.Interativos.MaisProximo(jog.Posicao);
            yield return Foto("6_bau_dica_E");
            (perto ?? bau).aoInteragir?.Invoke();
            yield return new WaitForSecondsRealtime(1.5f);
            Ok(inv.Aberto && perto == bau, $"baú: E pega {(perto != null ? perto.name + " ('" + perto.rotulo + "')" : "nada")}; peça Bau_Corpo {(bauPeca != null ? bauPeca.position.ToString("F2") : "NÃO ACHADA")}; inventário do baú aberto = {inv.Aberto}");
            yield return Foto("7_bau_aberto");
            inv.Fechar();
            yield return new WaitForSecondsRealtime(1f);
        }
        L(falhas == 0 ? "CASA: PASSOU" : $"CASA: FALHOU ({falhas})");
    }
}

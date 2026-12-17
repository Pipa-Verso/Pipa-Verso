// 11/11/2026 (agente item 2): prova de "vestir roupa nova tira a roupa do corpo base da mesma vaga" no guarda-roupa da casa.
// Em Play: (menu -> Continuar), abre o guarda-roupa (Jogo.AbrirNaCasa), veste peças como o clique da célula faz, mede as partes
// "roupa" do corpo base que continuam montadas, fotografa (frente/lado/perto) e confirma; depois fotografa no mundo e recarrega a ficha.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script
{
    const string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/roupa-substitui-2026-11-11/";
    const string Log = "D:/Pipa Verse/Pipa-Verse/tools/ue/i2_log.txt";
    static readonly StringBuilder sb = new StringBuilder();
    static IEnumerator<double> rot;
    static double espera;
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        System.IO.Directory.CreateDirectory(Pasta);
        sb.Clear(); PipaVerse.Demo.EstadoDemo.SemGravar = true;
        rot = Passos(); espera = 0;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        return "teste iniciado";
    }

    static void L(string s) { sb.AppendLine(System.DateTime.Now.ToString("HH:mm:ss") + " " + s); System.IO.File.WriteAllText(Log, sb.ToString()); }

    static void Tick()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Tick; L("saiu do Play"); return; }
        if (EditorApplication.timeSinceStartup < espera) return;
        try
        {
            if (!rot.MoveNext()) { EditorApplication.update -= Tick; L("FIM"); return; }
            espera = EditorApplication.timeSinceStartup + rot.Current;
        }
        catch (System.Exception e) { EditorApplication.update -= Tick; L("ERRO " + e); }
    }

    static object Campo(object o, string n) => o.GetType().GetField(n, F)?.GetValue(o);
    static void Chamar(object o, string n, params object[] a) => o.GetType().GetMethod(n, F).Invoke(o, a);

    static string Medir(PipaVerse.AvatarProprio.AvatarMontado m)
    {
        var s = new StringBuilder();
        int roupaBase = 0;
        foreach (var kv in m.pecaDe)
        {
            var r = kv.Key as SkinnedMeshRenderer; if (r == null || !r.gameObject.activeInHierarchy) continue;
            var p = kv.Value;
            if (p.tipo == PipaVerse.AvatarProprio.TipoPeca.Base && m.papeis.TryGetValue(r, out var papel) && papel == "roupa")
            {
                roupaBase++;
                s.Append($" [roupa do corpo base montada: {r.name} {r.sharedMesh.triangles.Length / 3} tri, centro y {r.sharedMesh.bounds.center.y:F2}]");
            }
        }
        var pecas = string.Join(", ", m.pecas.Select(id => { var e = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia.Entrada(id); return e != null && e.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa ? $"{e.nome} ({e.categoria})" : null; }).Where(x => x != null));
        return $"roupas: {pecas} | partes de roupa do corpo base montadas: {roupaBase}" + s;
    }

    static void Foto(string nome) { ScreenCapture.CaptureScreenshot(Pasta + nome + ".png", 2); L("foto " + nome); }

    static IEnumerator<double> Passos()
    {
        // 1) do menu até o jogo
        if (PipaVerse.Demo.TelaAbertura.MenuAberto) { L("menu: Continuar"); PipaVerse.Demo.TelaAbertura.PercursoContinuar(); }
        PipaVerse.Jogo j = null; object aj = null; double t0 = EditorApplication.timeSinceStartup;
        while (EditorApplication.timeSinceStartup - t0 < 240)
        {
            j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
            aj = j != null ? Campo(j, "avatarJogador") : null;
            var pronto = aj != null && (bool)aj.GetType().GetProperty("Pronto").GetValue(aj);
            var tela = j != null ? Campo(j, "tela")?.ToString() : "-";
            if (pronto && tela == "Jogo" && !PipaVerse.Demo.TelaAbertura.MenuAberto) break;
            yield return 1.0;
        }
        if (aj == null) { L("FALHA: jogo/avatar não ficou pronto"); yield break; }
        yield return 8.0;   // cidade assentando
        // o menu "Bem-vindo de volta" ficou desenhado por cima (tela=Jogo): fecha como o Continuar faz (menu.Mostrar(false))
        var menu = Campo(j, "menu");
        if (menu != null) { menu.GetType().GetMethod("Mostrar").Invoke(menu, new object[] { false, false, false }); L("menu fechado"); }
        yield return 2.0;
        var mont = (PipaVerse.AvatarProprio.AvatarMontado)aj.GetType().GetProperty("Montado").GetValue(aj);
        L("ANTES (save): " + Medir(mont));
        Foto("00_mundo_antes");
        yield return 1.0;

        // 2) guarda-roupa da casa
        j.AbrirNaCasa(true);
        yield return 3.0;
        var cg = Campo(j, "criacaoGenies");
        L("guarda-roupa aberto: " + (bool)Campo(j, "guardaRoupaAberto"));
        var m = mont;
        var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
        // (id, rótulo) na ordem do Eduardo: calça jeans, bermuda, blusa/moletom; mais as peças sem recorte nenhum
        var passos = new (string id, string nome)[]
        {
            ("WardrobeGear/d506d6266ee70d95", "01_calca_jeans_dark_blue"),   // a do print (recorte vazio)
            ("ReeloWear/Calca_C3", "02_calca_jeans_destroyed"),
            ("ReeloWear/Bermuda_B1", "03_bermuda_jeans"),
            ("ReeloWear/Moletom_M2", "04_blusa_gola_alta"),
            ("WardrobeGear/recRxMgOzKdZ04kB9", "05_chill_jacket"),
            ("ReeloWear/Moletom_M1", "06_moletom_meio_ziper"),
            ("WardrobeGear/d506d6266ee70d95", "07_final_calca_jeans"),
        };
        foreach (var (id, nome) in passos)
        {
            var e = cat.Entrada(id);
            if (e == null) { L("sem a peça " + id); continue; }
            // o mesmo que o clique na célula da peça (CriacaoGenies.Preencher, caso das roupas)
            Chamar(cg, "LimparRoupaLocalDaCategoria", e.categoria);
            Chamar(cg, "MarcarVagaDoCatalogo", e.categoria);
            if (!m.Vestida(id)) m.Vestir(id);
            Chamar(cg, "SincronizarVagasDeFora");
            yield return 1.5;
            L($"{nome}: vestiu {e.nome} ({e.categoria}) -> " + Medir(m));
            cg.GetType().GetField("giro", F).SetValue(cg, 0f); cg.GetType().GetField("zoomAlvo", F).SetValue(cg, 0f);
            yield return 1.2; Foto(nome + "_frente");
            cg.GetType().GetField("giro", F).SetValue(cg, 90f);
            yield return 1.2; Foto(nome + "_lado");
            cg.GetType().GetField("giro", F).SetValue(cg, 20f); cg.GetType().GetField("zoomAlvo", F).SetValue(cg, 0.45f);
            yield return 1.5; Foto(nome + "_perto");
            cg.GetType().GetField("giro", F).SetValue(cg, 0f); cg.GetType().GetField("zoomAlvo", F).SetValue(cg, 0f);
            yield return 0.8;
        }
        // 3) confirmar e ver no mundo
        var ficha = m.Ficha();
        Chamar(cg, "Confirmar");
        yield return 4.0;
        L("guarda-roupa aberto depois de confirmar: " + (bool)Campo(j, "guardaRoupaAberto"));
        L("NO MUNDO: " + Medir(m));
        Foto("08_mundo_depois_de_confirmar");
        yield return 1.0;
        // 4) carregar a ficha de novo (como o save ao abrir o jogo)
        var est = Campo(j, "estado");
        string fichaSalva = est != null ? (string)est.GetType().GetField("avatarGenies", F)?.GetValue(est) : null;
        L("ficha no estado == ficha montada: " + (fichaSalva == ficha));
        var carregar = aj.GetType().GetMethod("Carregar");
        carregar.Invoke(aj, new object[] { fichaSalva ?? ficha });
        yield return 6.0;
        var m2 = (PipaVerse.AvatarProprio.AvatarMontado)aj.GetType().GetProperty("Montado").GetValue(aj);
        L("DEPOIS DE RECARREGAR A FICHA: " + Medir(m2));
        Foto("09_mundo_ficha_recarregada");
        yield return 1.0;
    }
}

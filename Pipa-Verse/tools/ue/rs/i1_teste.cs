// 11/11/2026 (agente item 1): prova de que TODAS as roupas nossas (ReeloWear/*) aparecem com a miniatura PNG no guarda-roupa.
// Em Play: (menu -> Continuar), abre o guarda-roupa da casa (Jogo.AbrirNaCasa(true)), passa por Masculino/Feminino e por cada
// categoria que tem roupa nossa, conta as células que caíram no texto (ícone nulo) e as nossas que mostram a imagem, rola a grade
// até a 1ª peça nossa e fotografa. Fecha sem confirmar (Cancelar). Log em tools/ue/i1_log.txt.
using UnityEngine; using UnityEngine.UI; using UnityEditor; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script
{
    const string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/catalogo-png-2026-11-11/";
    const string Log = "D:/Pipa Verse/Pipa-Verse/tools/ue/i1_log.txt";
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
    static void Foto(string nome) { ScreenCapture.CaptureScreenshot(Pasta + nome + ".png", 1); L("foto " + nome); }

    static IEnumerator<double> Passos()
    {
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
        yield return 6.0;
        // a missão do cachorro deixa um diálogo aberto (AbrirNaCasa recusa com diálogo ativo): abre direto o mesmo guarda-roupa
        var abriu = j.GetType().GetMethod("AbrirGuardaRoupa", F).Invoke(j, new object[] { true, null, null });
        L("AbrirGuardaRoupa: " + abriu);
        yield return 3.0;
        var cg = Campo(j, "criacaoGenies");
        L("guarda-roupa aberto: " + (bool)Campo(j, "guardaRoupaAberto"));
        var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
        var nossas = cat.entradas.Where(e => e != null && e.noCatalogo && e.tipo == PipaVerse.AvatarProprio.TipoPeca.Roupa && e.id.StartsWith("ReeloWear/")).ToList();
        L($"roupas nossas no guarda-roupa: {nossas.Count}; com ícone carregado: {nossas.Count(e => e.icone != null)}");
        foreach (var e in nossas.Where(e => e.icone == null)) L("  SEM ÍCONE: " + e.id + " " + e.nome);
        var grade = (RectTransform)Campo(cg, "grade");
        var area = (RectTransform)Campo(cg, "areaGrade");
        int falhasTotal = 0, okTotal = 0, n = 0;
        foreach (var masc in new[] { true, false })
        {
            var naAba = nossas.Where(e => PipaVerse.AvatarProprio.Publico.NaAba(e.publico, masc)).ToList();
            foreach (var categoria in naAba.Select(e => e.categoria).Distinct())
            {
                Chamar(cg, "MudarPublico", masc);
                yield return 0.5;
                Chamar(cg, "MudarSub", categoria);
                yield return 2.5;
                var esperadas = naAba.Where(e => e.categoria == categoria).ToList();
                var porTex = esperadas.Where(e => e.icone != null).GroupBy(e => e.icone).ToDictionary(g => g.Key, g => g.First());
                int celulas = 0, textos = 0; var vistas = new HashSet<string>(); RectTransform primeira = null;
                for (int i = 0; i < grade.childCount; i++)
                {
                    var c = (RectTransform)grade.GetChild(i);
                    if (c.name != "op") continue;
                    celulas++;
                    var t = c.Find("t");
                    if (t != null) { textos++; L($"  TEXTO NO LUGAR DA FOTO: {t.GetComponent<Text>()?.text}"); }
                    var ic = c.Find("icone")?.GetComponent<Image>();
                    if (ic != null && ic.sprite != null && porTex.TryGetValue(ic.sprite.texture, out var e)) { vistas.Add(e.id); if (primeira == null) primeira = c; }
                }
                var faltam = esperadas.Where(e => !vistas.Contains(e.id)).ToList();
                falhasTotal += textos + faltam.Count; okTotal += vistas.Count;
                L($"{(masc ? "Masculino" : "Feminino")} / {categoria}: {celulas} células, {textos} só com texto; nossas com foto {vistas.Count}/{esperadas.Count}: {string.Join(", ", esperadas.Select(e => e.id.Substring(10) + (vistas.Contains(e.id) ? " OK" : " FALTA")))}");
                // rola até a 1ª peça nossa
                if (primeira != null)
                {
                    float y = -primeira.anchoredPosition.y - 50f;
                    float max = Mathf.Max(0f, grade.rect.height - area.rect.height);
                    grade.anchoredPosition = new Vector2(grade.anchoredPosition.x, Mathf.Clamp(y, 0f, max));
                    var sr = area.GetComponent<ScrollRect>(); if (sr != null) sr.velocity = Vector2.zero;
                }
                yield return 0.8;
                n++;
                Foto($"{n:00}_{(masc ? "masculino" : "feminino")}_{categoria}");
                yield return 0.6;
            }
        }
        L($"RESUMO: {okTotal} roupas nossas com foto; problemas (texto ou faltando): {falhasTotal}");
        // fecha sem confirmar (volta ao visual de antes)
        try { Chamar(cg, "Voltar"); } catch (System.Exception ex) { L("cancelar: " + ex.GetBaseException().Message); }
        yield return 2.0;
        L("guarda-roupa aberto no fim: " + (bool)Campo(j, "guardaRoupaAberto"));
    }
}

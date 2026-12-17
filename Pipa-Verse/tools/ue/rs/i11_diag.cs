// 11/11/2026 (agente item 11): diagnóstico das roupas Reelo Wear com brilho azul/preto no guarda-roupa.
// Em Play: Continuar, abre o guarda-roupa, veste peça por peça e despeja o material REAL de cada renderer (shader, palavras-chave,
// texturas com formato/tamanho, metal/lisura) e fotografa. Só lê; não grava nada em Assets.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Text; using System.Collections.Generic;
public static class Script
{
    public static string Pasta = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/texturas-reelowear-2026-11-11/";
    public static string Prefixo = "depois_";
    const string Log = "D:/Pipa Verse/Pipa-Verse/tools/ue/i11_log.txt";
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
        return "diag iniciado";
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

    static string Tex(Material m, string p)
    {
        if (!m.HasProperty(p)) return p + "=(sem)";
        var t = m.GetTexture(p);
        if (t == null) return p + "=NULL";
        var t2 = t as Texture2D;
        return $"{p}={t.name} {t.width}x{t.height}" + (t2 != null ? $" {t2.format} mips{t2.mipmapCount} lin={!t2.isDataSRGB}" : " " + t.GetType().Name) + $" id{t.GetInstanceID()} mem{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) / 1024}KB";
    }

    public static string Despejar(PipaVerse.AvatarProprio.AvatarMontado m, string id)
    {
        var s = new StringBuilder();
        foreach (var kv in m.pecaDe)
        {
            var r = kv.Key as SkinnedMeshRenderer; if (r == null) continue;
            if (kv.Value == null || kv.Value.id != id) continue;
            foreach (var mat in r.sharedMaterials)
            {
                if (mat == null) { s.Append("\n   mat NULL"); continue; }
                s.Append($"\n   [{r.name} ativo={r.gameObject.activeInHierarchy}] mat={mat.name} shader={mat.shader.name} kw=[{string.Join(",", mat.shaderKeywords)}]");
                foreach (var p in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap", "_DetailNormalMap" }) s.Append("\n      " + Tex(mat, p));
                foreach (var f in new[] { "_Metallic", "_Smoothness", "_GlossMapScale", "_BumpScale", "_WorkflowMode", "_SmoothnessTextureChannel", "_EnvironmentReflections", "_SpecularHighlights", "_Surface" })
                    if (mat.HasProperty(f)) s.Append($" {f}={mat.GetFloat(f):0.###}");
                if (mat.HasProperty("_BaseColor")) s.Append(" _BaseColor=" + mat.GetColor("_BaseColor"));
                var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb); s.Append(" mpbVazio=" + mpb.isEmpty);
            }
        }
        return s.ToString();
    }

    static void Foto(string nome) { ScreenCapture.CaptureScreenshot(Pasta + Prefixo + nome + ".png", 2); L("foto " + nome); }

    public static string Mundo = "ReeloWear/Calca_C3";
    public static (string id, string nome)[] Lista = new (string, string)[]
    {
        ("ReeloWear/Calca_C1", "calca_C1"),
        ("ReeloWear/Calca_C3", "calca_C3_destroyed"),
        ("ReeloWear/Bermuda_B1", "bermuda_B1"),
        ("ReeloWear/Moletom_M2", "moletom_M2_gola_alta"),
        ("WardrobeGear/recRxMgOzKdZ04kB9", "chill_jacket"),
        ("ReeloWear/Moletom_M1", "moletom_M1"),
    };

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
        var menu = Campo(j, "menu");
        if (menu != null) { menu.GetType().GetMethod("Mostrar").Invoke(menu, new object[] { false, false, false }); L("menu fechado"); }
        if (Campo(j, "tela")?.ToString() != "Jogo" && menu != null)
        {
            var av = menu.GetType().GetField("aoVoltar", F)?.GetValue(menu) as System.Action;
            av?.Invoke(); L("tela era Menu: aoVoltar -> tela=" + Campo(j, "tela"));
        }
        yield return 1.0;
        var m = (PipaVerse.AvatarProprio.AvatarMontado)aj.GetType().GetProperty("Montado").GetValue(aj);
        j.AbrirNaCasa(true);
        yield return 3.0;
        var cg = Campo(j, "criacaoGenies");
        L("guarda-roupa aberto: " + (bool)Campo(j, "guardaRoupaAberto"));
        var cat = PipaVerse.AvatarProprio.CatalogoAvatar.Instancia;
        foreach (var (id, nome) in Lista)
        {
            var e = cat.Entrada(id);
            if (e == null) { L("sem a peça " + id); continue; }
            Chamar(cg, "LimparRoupaLocalDaCategoria", e.categoria);
            Chamar(cg, "MarcarVagaDoCatalogo", e.categoria);
            if (!m.Vestida(id)) m.Vestir(id);
            Chamar(cg, "SincronizarVagasDeFora");
            yield return 2.0;
            L($"{nome}: {e.nome} ({e.categoria})" + Despejar(m, id));
            cg.GetType().GetField("giro", F).SetValue(cg, 0f); cg.GetType().GetField("zoomAlvo", F).SetValue(cg, 0f);
            yield return 1.2; Foto(nome + "_frente");
            cg.GetType().GetField("giro", F).SetValue(cg, 90f);
            yield return 1.2; Foto(nome + "_lado");
            cg.GetType().GetField("giro", F).SetValue(cg, 0f);
            yield return 0.5;
        }
        // fase B: Voltar (fecha sem confirmar -> CatalogoAvatar.SoltarNaoUsadas devolve as texturas ao disco) e abre de novo
        L("Voltar (fecha sem confirmar)");
        Chamar(cg, "Voltar");
        yield return 6.0;
        L("guarda-roupa aberto: " + (bool)Campo(j, "guardaRoupaAberto"));
        j.AbrirNaCasa(true);
        yield return 3.0;
        L("reaberto: " + (bool)Campo(j, "guardaRoupaAberto"));
        m = (PipaVerse.AvatarProprio.AvatarMontado)aj.GetType().GetProperty("Montado").GetValue(aj);
        foreach (var (id, nome) in Lista)
        {
            var e = cat.Entrada(id);
            if (e == null) continue;
            Chamar(cg, "LimparRoupaLocalDaCategoria", e.categoria);
            Chamar(cg, "MarcarVagaDoCatalogo", e.categoria);
            if (!m.Vestida(id)) m.Vestir(id);
            Chamar(cg, "SincronizarVagasDeFora");
            cg.GetType().GetField("giro", F).SetValue(cg, 0f); cg.GetType().GetField("zoomAlvo", F).SetValue(cg, 0f);
            yield return 3.0; Foto("reaberto_" + nome + "_frente");   // sem nenhum GetTexture deste roteiro antes
            yield return 1.0;
            cg.GetType().GetField("giro", F).SetValue(cg, 90f);
            yield return 1.5; Foto("reaberto_" + nome + "_lado");
            yield return 1.0;
            L($"REABERTO {nome}: {e.nome}" + Despejar(m, id));
            cg.GetType().GetField("giro", F).SetValue(cg, 0f);
            yield return 1.0;
        }
        if (Mundo != null)
        {
            var e = cat.Entrada(Mundo);
            Chamar(cg, "LimparRoupaLocalDaCategoria", e.categoria);
            Chamar(cg, "MarcarVagaDoCatalogo", e.categoria);
            if (!m.Vestida(Mundo)) m.Vestir(Mundo);
            Chamar(cg, "SincronizarVagasDeFora");
            yield return 2.0;
            Chamar(cg, "Confirmar");   // SemGravar ligado: o save do Eduardo não é gravado
            yield return 8.0;
            L("NO MUNDO com " + e.nome + Despejar(m, Mundo));
            Foto("mundo_" + e.id.Replace("/", "_"));
            yield return 2.0;
            yield break;
        }
        Chamar(cg, "Voltar");
        yield return 3.0;
        L("fechado sem confirmar");
    }
}

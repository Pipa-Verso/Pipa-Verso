// 13/11 t32 PROVA 4 (rodada4) = a prova3, só que o prova.sh agora leva MESMO o jogador ao Campão (na Fase D o tel.sh foi chamado com
// a sintaxe errada — pos e as coordenadas em 2 argumentos — e o jogador ficou no Centro, com a lua atrás do prédio). Saída rodada4/prova4.txt.
// t32 (13/11/2026) PROVA 3 (rodada3: curva nova do disco; rodar com o jogador no Campão da Praça, céu aberto — na Fase C a lua ficou atrás de um prédio do Centro). Base: PROVA 2 — "o sol e a lua fixos no céu e só ir sumindo". Roda DENTRO do Play já aberto com a cidade (não entra/
// sai do Play, não grava nada no projeto, não mexe no save). Precisa do diálogo fechado (db_modo_livre.cs + fechar_dialogo.cs antes).
// Mesma câmera da 1ª prova (mira o meio entre o sol e a lua, pitch 0,55). Fotos em horas da subida/descida e mede NA FOTO o brilho
// do disco (pixel no lugar do sol/da lua na tela): tem que cair aos poucos (vis 1 → 0,5 → 0,26 → 0) e não ficar 225 até sumir de vez.
// Saída: t32_sol_lua/rodada4/prova4.txt (FIM no fim) e fotos t32_sol_lua/rodada4/fotos/<nome>.png. Devolve hora e câmera.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
public static class Script
{
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t32_sol_lua/rodada4/";
    static readonly float[] HORAS = { 12f, 16.75f, 17f, 17.25f, 17.5f, 17.75f, 17.92f, 18.25f, 18.75f, 22f, 5.25f, 5.75f };
    static double t0; static int i, etapa; static StringBuilder info; static float yaw0, horaAntes, camYaw0, camPitch0; static object rig; static bool forcada0; static FieldInfo fForcada;
    static Vector3 dSol, dLua; static string arqAnt; static float horaAnt; static bool solAnt;

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "sem CicloDiaNoite (cidade não carregada)";
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
        var dlg = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>();
        if (dlg != null && dlg.Ativo) return "ABORTADO: DIÁLOGO ABERTO — rode db_modo_livre.cs e fechar_dialogo.cs antes";
        rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
        camYaw0 = (float)rig.GetType().GetField("yaw").GetValue(rig); camPitch0 = (float)rig.GetType().GetField("pitch").GetValue(rig);
        yaw0 = (float)typeof(PipaVerse.CicloDiaNoite).GetField("solYaw0", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ci);
        horaAntes = PipaVerse.CicloDiaNoite.Hora;
        fForcada = typeof(PipaVerse.CicloDiaNoite).GetField("horaForcada", BindingFlags.Instance | BindingFlags.NonPublic); forcada0 = (bool)fForcada.GetValue(ci);
        dSol = Quaternion.Euler(50f, yaw0 - 20f, 0f) * Vector3.back; dLua = Quaternion.Euler(38f, yaw0 + 28f, 0f) * Vector3.back;
        System.IO.Directory.CreateDirectory(P + "fotos");
        info = new StringBuilder($"t32 prova4 {System.DateTime.Now:HH:mm:ss} giro original {yaw0:F1}° (disco = máx. da luminância 0–255 num raio de 6 px do centro do astro; céu = média do anel de 40–50 px)\n");
        i = 0; etapa = 0; arqAnt = null; t0 = EditorApplication.timeSinceStartup;
        EditorApplication.update -= T; EditorApplication.update += T;
        return "t32 prova4 começou (~35 s); resultado em " + P + "prova4.txt (linha FIM)";
    }

    static void Mirar()
    {
        var d = (dSol + dLua).normalized;
        rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z));
        rig.GetType().GetField("pitch").SetValue(rig, 0.55f);
    }

    static string Nome(float h) => $"{(int)h:00}h{Mathf.RoundToInt((h - (int)h) * 60f):00}";

    // mede a foto anterior (o arquivo só existe depois do fim do quadro)
    static void Medir()
    {
        if (arqAnt == null) return;
        var cam = Camera.main; var tex = new Texture2D(2, 2);
        if (!System.IO.File.Exists(arqAnt) || !tex.LoadImage(System.IO.File.ReadAllBytes(arqAnt))) { info.Append($"  (foto {arqAnt} não lida)\n"); return; }
        var d = solAnt ? dSol : dLua; var sp = cam.WorldToScreenPoint(cam.transform.position + d * 1000f);
        float kx = tex.width / (float)cam.pixelWidth, ky = tex.height / (float)cam.pixelHeight; int cx = Mathf.RoundToInt(sp.x * kx), cy = Mathf.RoundToInt(sp.y * ky);
        float disco = 0f, ceu = 0f; int nc = 0;
        for (int y = -50; y <= 50; y++) for (int x = -50; x <= 50; x++)
        {
            int px = cx + x, py = cy + y; if (px < 0 || py < 0 || px >= tex.width || py >= tex.height) continue;
            var c = tex.GetPixel(px, py); float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) * 255f; float r2 = x * x + y * y;
            if (r2 <= 36f) disco = Mathf.Max(disco, l); else if (r2 >= 1600f && r2 <= 2500f) { ceu += l; nc++; }
        }
        Object.DestroyImmediate(tex);
        info.Append($"  medida na foto: {(solAnt ? "SOL" : "LUA")} na tela ({cx},{cy}) disco={disco:F0} céu em volta={(nc > 0 ? ceu / nc : 0):F0} contraste={(disco - (nc > 0 ? ceu / nc : 0)):F0}\n");
    }

    static void T()
    {
        if (!Application.isPlaying) { EditorApplication.update -= T; return; }
        double t = EditorApplication.timeSinceStartup - t0;
        if (i < HORAS.Length) Mirar();
        if (etapa == 0) { Medir(); arqAnt = null; if (i >= HORAS.Length) { Fim(); return; } PipaVerse.CicloDiaNoite.DefinirHora(HORAS[i]); t0 = EditorApplication.timeSinceStartup; etapa = 1; }
        else if (etapa == 1 && t > 2.0)
        {
            float h = HORAS[i]; PipaVerse.CicloDiaNoite.DefinirHora(h);
            arqAnt = P + "fotos/" + Nome(h) + ".png"; horaAnt = h; solAnt = h >= 6f && h < 18f;
            ScreenCapture.CaptureScreenshot(arqAnt, 1);
            var s = RenderSettings.sun;
            info.Append($"{Nome(h)}: solVis {Shader.GetGlobalFloat("_PV_SolVis"):F2} luaVis {Shader.GetGlobalFloat("_PV_LuaVis"):F2} luz força {s.intensity:F3} rot ({s.transform.eulerAngles.x:F1},{s.transform.eulerAngles.y:F1})\n");
            etapa = 2; t0 = EditorApplication.timeSinceStartup;
        }
        else if (etapa == 2 && t > 1.0) { i++; etapa = 0; }
    }

    static void Fim()
    {
        EditorApplication.update -= T;
        PipaVerse.CicloDiaNoite.DefinirHora(horaAntes); fForcada.SetValue(PipaVerse.CicloDiaNoite.Instancia, forcada0);
        rig.GetType().GetField("yaw").SetValue(rig, camYaw0); rig.GetType().GetField("pitch").SetValue(rig, camPitch0);
        info.Append("ESPERADO (simulado, ±10): disco do sol 12h00 225 · 16h45 ~222 · 17h00 ~200 · 17h15 ~180 · 17h30 ~160 · 17h45 ~140 · 17h55 ≈ céu; lua visível às 22h00 (contraste > 0), mais fraca às 18h45/05h15 e ≈ céu às 18h15/05h45.\nFIM\n");
        System.IO.File.WriteAllText(P + "prova4.txt", info.ToString());
    }
}

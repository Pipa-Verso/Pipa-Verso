// t32 (12/11/2026) PROVA — sol e lua fixos no céu. Roda DENTRO de um Play já aberto com a ReeloCity carregada
// (não entra/sai do Play, não grava nada no projeto, não mexe no save).
// 1) varre as 24 h em passos de 1 min do jogo (síncrono): mede salto da força da luz, quantas vezes a direção troca e se sol/lua
//    andaram no céu → tools/agentes_12-11/t32_sol_lua/varredura.txt
// 2) fotos com a MESMA câmera (mira o meio entre o lugar fixo do sol e o da lua) às 12h00, 17h15, 22h00 e 06h45
//    → t32_sol_lua/fotos/depois_*.png e medidas_depois.txt (última linha "FIM" quando acabou, ~12 s)
// No fim devolve a hora e a câmera de antes.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text;
public static class Script
{
    const string P = "D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t32_sol_lua/";
    static readonly float[] HORAS = { 12f, 17.25f, 22f, 6.75f };
    static readonly string[] NOMES = { "1_meio_dia_12h00", "2_entardecer_17h15", "3_noite_22h00", "4_amanhecer_06h45" };
    static double t0; static int i, etapa; static string info; static float yaw0, horaAntes, camYaw0, camPitch0; static object rig; static bool forcada0; static FieldInfo fForcada;

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var ci = PipaVerse.CicloDiaNoite.Instancia; if (ci == null) return "sem CicloDiaNoite (cidade não carregada)";
        var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (jogo == null) return "sem Jogo";
        rig = typeof(PipaVerse.Jogo).GetField("rig", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(jogo);
        camYaw0 = (float)rig.GetType().GetField("yaw").GetValue(rig); camPitch0 = (float)rig.GetType().GetField("pitch").GetValue(rig);
        yaw0 = (float)typeof(PipaVerse.CicloDiaNoite).GetField("solYaw0", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ci);
        horaAntes = PipaVerse.CicloDiaNoite.Hora;
        fForcada = typeof(PipaVerse.CicloDiaNoite).GetField("horaForcada", BindingFlags.Instance | BindingFlags.NonPublic); forcada0 = (bool)fForcada.GetValue(ci);
        string v = Varrer();
        System.IO.Directory.CreateDirectory(P + "fotos");
        i = 0; etapa = 0; info = $"giro do sol original da cena {yaw0:F1}°\n"; t0 = EditorApplication.timeSinceStartup;
        EditorApplication.update -= T; EditorApplication.update += T;
        return ("fotos em andamento (~12 s, medidas_depois.txt termina com FIM) | " + v).Replace("\"", "'");
    }

    static string Varrer()
    {
        var s = RenderSettings.sun; var sb = new StringBuilder();
        float maxDI = 0f, hDI = 0f, maxSV = 0f, maxLV = 0f, iAnt = -1f, svAnt = 0f, lvAnt = 0f, movSol = 0f, movLua = 0f;
        int trocas = 0; string txtTrocas = ""; Quaternion rAnt = Quaternion.identity; Vector4 sd0 = default, ld0 = default;
        for (int m = 0; m <= 24 * 60; m++)
        {
            float h = m / 60f; PipaVerse.CicloDiaNoite.DefinirHora(h);
            float it = s.intensity, sv = Shader.GetGlobalFloat("_PV_SolVis"), lv = Shader.GetGlobalFloat("_PV_LuaVis");
            Vector4 sd = Shader.GetGlobalVector("_PV_SolDir"), ld = Shader.GetGlobalVector("_PV_LuaDir");
            if (m == 0) { sd0 = sd; ld0 = ld; }
            movSol = Mathf.Max(movSol, Vector3.Angle(sd, sd0)); movLua = Mathf.Max(movLua, Vector3.Angle(ld, ld0));
            if (iAnt >= 0f)
            {
                float di = Mathf.Abs(it - iAnt); if (di > maxDI) { maxDI = di; hDI = h; }
                maxSV = Mathf.Max(maxSV, Mathf.Abs(sv - svAnt)); maxLV = Mathf.Max(maxLV, Mathf.Abs(lv - lvAnt));
                float ang = Quaternion.Angle(rAnt, s.transform.rotation);
                if (ang > 0.01f) { trocas++; txtTrocas += $"{h:F2}h: girou {ang:F1}° com a força {iAnt:F4}->{it:F4}; "; }
            }
            if (m % 30 == 0) sb.Append($"{m / 60:00}:{m % 60:00} força {it:F3} solVis {sv:F2} luaVis {lv:F2} noite {PipaVerse.CicloDiaNoite.Noite:F2} luz rot {s.transform.eulerAngles.x:F0}/{s.transform.eulerAngles.y:F0}\n");
            iAnt = it; svAnt = sv; lvAnt = lv; rAnt = s.transform.rotation;
        }
        PipaVerse.CicloDiaNoite.DefinirHora(horaAntes);
        var r = $"maior salto da força da luz em 1 min do jogo: {maxDI:F4} (às {hDI:F2}h) | maior salto solVis {maxSV:F4}, luaVis {maxLV:F4}\n" +
                $"sol andou no céu {movSol:F2}°, lua andou {movLua:F2}° em 24 h | trocas de direção da luz: {trocas} -> {txtTrocas}\n" + sb;
        System.IO.File.WriteAllText(P + "varredura.txt", r);
        return r.Substring(0, Mathf.Min(r.Length, 500));
    }

    static void Mirar()
    {
        var dSol = Quaternion.Euler(50f, yaw0 - 20f, 0f) * Vector3.back; var dLua = Quaternion.Euler(38f, yaw0 + 28f, 0f) * Vector3.back;
        var d = (dSol + dLua).normalized;
        rig.GetType().GetField("yaw").SetValue(rig, Mathf.Atan2(d.x, -d.z));
        rig.GetType().GetField("pitch").SetValue(rig, 0.55f);
    }

    static void T()
    {
        double t = EditorApplication.timeSinceStartup - t0;
        if (i < HORAS.Length) Mirar();
        if (etapa == 0) { PipaVerse.CicloDiaNoite.DefinirHora(HORAS[i]); t0 = EditorApplication.timeSinceStartup; etapa = 1; }
        else if (etapa == 1 && t > 2.0)
        {
            PipaVerse.CicloDiaNoite.DefinirHora(HORAS[i]);
            ScreenCapture.CaptureScreenshot(P + "fotos/depois_" + NOMES[i] + ".png", 1);
            var s = RenderSettings.sun; var e = s.transform.eulerAngles;
            info += $"{NOMES[i]}: luz rot ({e.x:F1}, {e.y:F1}) força {s.intensity:F3} sombra {s.shadowStrength:F2} noite {PipaVerse.CicloDiaNoite.Noite:F2}" +
                    $" solVis {Shader.GetGlobalFloat("_PV_SolVis"):F2} luaVis {Shader.GetGlobalFloat("_PV_LuaVis"):F2}\n";
            etapa = 2; t0 = EditorApplication.timeSinceStartup;
        }
        else if (etapa == 2 && t > 0.8)
        {
            i++;
            if (i >= HORAS.Length)
            {
                EditorApplication.update -= T;
                PipaVerse.CicloDiaNoite.DefinirHora(horaAntes); fForcada.SetValue(PipaVerse.CicloDiaNoite.Instancia, forcada0);   // modo Dia/Noite do jogador volta a valer
                rig.GetType().GetField("yaw").SetValue(rig, camYaw0); rig.GetType().GetField("pitch").SetValue(rig, camPitch0);
                System.IO.File.WriteAllText(P + "medidas_depois.txt", info + "FIM\n");
                return;
            }
            etapa = 0;
        }
    }
}

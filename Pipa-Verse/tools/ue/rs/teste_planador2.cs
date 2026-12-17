using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var pl = j.GetComponent<PipaVerse.Planador>();
    var sb = new System.Text.StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_planador/";
    System.Collections.IEnumerator Rec()
    {
        var spawn = j.Posicao;
        // ---- salto duplo
        PipaVerse.Jogo.DirTeste = Vector3.zero; PipaVerse.Jogo.PularTeste = true;
        float t0 = Time.time, ult = -1; bool seg = false;
        while (Time.time - t0 < 6f)
        {
            float t = Time.time - t0;
            if (!seg && t > 0.25f) { PipaVerse.Jogo.PularTeste = true; seg = true; sb.AppendLine("2º pulo"); }
            if (t - ult > 0.1f) { ult = t; sb.AppendLine($"duplo {t:F2} ativo={pl.Ativo} clipe={j.PoseClipe} q={j.PoseQuadro:F1} y={j.Posicao.y:F2}"); }
            if (t > 1f && !pl.Ativo) break;
            yield return null;
        }
        PipaVerse.Jogo.DirTeste = null;
        yield return new WaitForSeconds(0.5f);
        // ---- queda de 25 m com fotos
        j.Teleportar(spawn + Vector3.up * 25f);
        t0 = Time.time; int foto = 0; string ant = "";
        while (Time.time - t0 < 14f)
        {
            string c = j.PoseClipe; float q = j.PoseQuadro;
            string chave = pl.Ativo ? c + ((int)(q / 8)).ToString() : "";
            if (pl.Ativo && chave != ant && foto < 14) { ant = chave; ScreenCapture.CaptureScreenshot(F + $"{foto++:00}_{c}_{q:00}.png"); sb.AppendLine($"foto {foto} {c} q={q:F1} y={j.Posicao.y:F2}"); }
            if (Time.time - t0 > 2f && !pl.Ativo && j.grounded) break;
            yield return null;
        }
        // ---- empinar: solta a pipa e mexe a mão da linha
        yield return new WaitForSeconds(0.5f);
        var tj = typeof(PipaVerse.Jogo); var bf = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var pipa = tj.GetField("pipa", bf).GetValue(jogo);
        pipa.GetType().GetMethod("Lancar").Invoke(pipa, new object[] { j.PosicaoMao() });
        tj.GetField("empinando", bf).SetValue(jogo, true);
        yield return new WaitForSeconds(3f);
        foreach (var m in new[] { 0f, 0.9f, -0.9f })
        {
            tj.GetField("maoLinha", bf).SetValue(jogo, m);
            float t1 = Time.time;
            while (Time.time - t1 < 1.2f) { tj.GetField("maoLinha", bf).SetValue(jogo, m); yield return null; }
            sb.AppendLine($"empinar maoLinha={m} clipe={j.PoseClipe} q={j.PoseQuadro:F1}");
            ScreenCapture.CaptureScreenshot(F + $"empinar_{m:+0.0;-0.0;0}.png");
            yield return null;
        }
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_planador2.txt", sb.ToString());
    }
    j.StartCoroutine(Rec());
    return "teste 2 iniciado";
} }

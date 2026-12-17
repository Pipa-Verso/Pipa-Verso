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
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_planador3.txt", sb.ToString());
    }
    j.StartCoroutine(Rec());
    return "teste 2 iniciado";
} }

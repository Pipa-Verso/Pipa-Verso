using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (j == null) return "sem jogador (Play?)";
    var pl = j.GetComponent<PipaVerse.Planador>();
    var sb = new System.Text.StringBuilder();
    System.Collections.IEnumerator Rec()
    {
        var spawn = j.Posicao;
        sb.AppendLine($"spawn {spawn:F2} podePlanar={pl.podePlanar}");
        j.Teleportar(spawn + Vector3.up * 20f); sb.AppendLine("QUEDA de 20 m");
        float t0 = Time.time, ult = -1;
        while (Time.time - t0 < 14f)
        {
            float t = Time.time - t0;
            if (t - ult > 0.1f) { ult = t; var pp = GameObject.Find("PipaPlanador"); sb.AppendLine($"{t:F2} ativo={pl.Ativo} clipe={j.PoseClipe} q={j.PoseQuadro:F1} pos={j.Posicao:F2} pipa={(pp != null && pp.activeSelf)} congelado={j.congelado}"); }
            if (t > 2f && !pl.Ativo && j.grounded) break;
            yield return null;
        }
        sb.AppendLine("SALTO DUPLO");
        yield return new WaitForSeconds(0.5f);
        PipaVerse.Jogo.DirTeste = Vector3.zero; PipaVerse.Jogo.PularTeste = true;
        t0 = Time.time; ult = -1; bool segundo = false;
        while (Time.time - t0 < 6f)
        {
            float t = Time.time - t0;
            if (!segundo && t > 0.3f) { PipaVerse.Jogo.PularTeste = true; segundo = true; sb.AppendLine("2º pulo"); }
            if (t - ult > 0.1f) { ult = t; var pp = GameObject.Find("PipaPlanador"); sb.AppendLine($"{t:F2} ativo={pl.Ativo} clipe={j.PoseClipe} q={j.PoseQuadro:F1} pos={j.Posicao:F2} pipa={(pp != null && pp.activeSelf)}"); }
            if (t > 1f && !pl.Ativo && j.grounded) break;
            yield return null;
        }
        PipaVerse.Jogo.DirTeste = null;
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_planador.txt", sb.ToString());
    }
    j.StartCoroutine(Rec());
    return "teste iniciado";
} }

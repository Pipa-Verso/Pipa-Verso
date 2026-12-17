using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pl = j.GetComponent<PipaVerse.Planador>(); var sb = new System.Text.StringBuilder();
    System.Collections.IEnumerator Rec()
    {
        var spawn = j.Posicao; j.Teleportar(spawn + Vector3.up * 30f);
        float t0 = Time.time, ult = -1; bool virou = false, reto = false;
        while (Time.time - t0 < 14f)
        {
            float t = Time.time - t0;
            if (!virou && j.PoseClipe == "pose_planar" && pl.Ativo) { virou = true; t0 = Time.time; t = 0; var dirLado = Quaternion.Euler(0, 90, 0) * j.transform.forward; PipaVerse.Jogo.DirTeste = dirLado; sb.AppendLine($"TECLA para a direita do planador: {dirLado:F2}"); }
            if (virou && !reto && t > 2.5f) { reto = true; PipaVerse.Jogo.DirTeste = Vector3.zero; sb.AppendLine("SOLTA a tecla"); }
            if (virou && t - ult > 0.25f) { ult = t; sb.AppendLine($"{t:F2} clipe={j.PoseClipe} q={j.PoseQuadro:F1} frente={j.transform.forward:F2} y={j.Posicao.y:F1}"); }
            if (virou && !pl.Ativo) break;
            yield return null;
        }
        PipaVerse.Jogo.DirTeste = null;
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_direcao.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "teste direção iniciado";
} }

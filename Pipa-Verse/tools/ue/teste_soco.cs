var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var g = j.GetComponent<PipaVerse.Golpes>();
var sb = new System.Text.StringBuilder("golpes=" + (g != null) + " pos0=" + j.Posicao.ToString("F2") + "\n");
System.Collections.IEnumerator Rec()
{
    yield return new UnityEngine.WaitForSeconds(0.3f);
    PipaVerse.Jogo.SocoTeste = true;
    float t0 = UnityEngine.Time.time, ult = -1; bool segundo = false;
    while (UnityEngine.Time.time - t0 < 3f)
    {
        float t = UnityEngine.Time.time - t0;
        if (!segundo && t > 0.3f) { PipaVerse.Jogo.SocoTeste = true; segundo = true; sb.AppendLine("2º toque"); }
        if (t - ult >= 0.1f) { ult = t; sb.AppendLine($"{t:F2} ativo={g.Ativo} clipe={j.PoseClipe} q={j.PoseQuadro:F0} cong={j.congelado}"); }
        if (t > 0.5f && !g.Ativo) break;
        yield return null;
    }
    sb.AppendLine("FIM pos=" + j.Posicao.ToString("F2") + " cong=" + j.congelado);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_soco.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste soco";

// corre 1 s e rola (botão); depois cai de uma laje alta e confere o rolamento automático
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var r = j.GetComponent<PipaVerse.Rolamento>();
j.Teleportar(new UnityEngine.Vector3(-60f, 0.1f, 65f));
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    yield return new UnityEngine.WaitForSeconds(0.4f);
    PipaVerse.Jogo.DirTeste = UnityEngine.Vector3.right; PipaVerse.Jogo.CorrerTeste = true;
    float t0 = UnityEngine.Time.time; bool rolou = false; float ult = -1;
    while (UnityEngine.Time.time - t0 < 2.6f)
    {
        float t = UnityEngine.Time.time - t0;
        if (!rolou && t > 1.0f) { PipaVerse.Jogo.RolarTeste = true; rolou = true; sb.AppendLine("ROLA"); }
        if (t - ult > 0.1f) { ult = t; sb.AppendLine($"{t:F2} rolando={r.Ativo} clipe={j.PoseClipe} q={j.PoseQuadro:F0} pos={j.Posicao:F2}"); }
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
    // queda de 4 m
    j.Teleportar(new UnityEngine.Vector3(-60f, 4.2f, 65f)); sb.AppendLine("QUEDA de 4 m");
    t0 = UnityEngine.Time.time; ult = -1;
    while (UnityEngine.Time.time - t0 < 2f)
    {
        float t = UnityEngine.Time.time - t0;
        if (t - ult > 0.1f) { ult = t; sb.AppendLine($"{t:F2} rolando={r.Ativo} clipe={j.PoseClipe} pos={j.Posicao:F2}"); }
        yield return null;
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_rolar.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "ok";

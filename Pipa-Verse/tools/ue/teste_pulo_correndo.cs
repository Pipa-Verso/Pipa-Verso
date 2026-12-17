// corre 1,5 s numa rua livre e pula; grava animação tocada e altura
var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var m = j.GetComponent<PipaVerse.Personagem>() ?? j.GetComponentInChildren<PipaVerse.Personagem>();
j.Teleportar(new UnityEngine.Vector3(-60f, 0.1f, 65f)); 
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    yield return new UnityEngine.WaitForSeconds(0.4f);
    PipaVerse.Jogo.DirTeste = UnityEngine.Vector3.right; PipaVerse.Jogo.CorrerTeste = true;
    float t0 = UnityEngine.Time.time; bool pulou = false; float ult = -1;
    while (UnityEngine.Time.time - t0 < 3f)
    {
        float t = UnityEngine.Time.time - t0;
        if (!pulou && t > 1.5f) { PipaVerse.Jogo.PularTeste = true; pulou = true; sb.AppendLine("PULO"); }
        if (t - ult > 0.05f) { ult = t; sb.AppendLine($"{t:F2} anim={(m != null ? m.Animacao : "?")} y={j.Posicao.y:F2} x={j.Posicao.x:F2}"); }
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_pulo.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "ok";

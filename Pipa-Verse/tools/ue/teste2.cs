var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
PipaVerse.EscadaDef e = null; foreach (var x in PipaVerse.Escadas.Todas) if (x.id == 1461) e = x;
var cc = j.GetComponent<UnityEngine.CharacterController>(); cc.enabled = false;
j.transform.position = e.Ponto(e.sIni - 0.7f, 0f, e.baseY + 0.05f); cc.enabled = true;
var T = typeof(PipaVerse.Jogador); var BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
System.Func<string, object> F = n => T.GetField(n, BF)?.GetValue(j);
var sb = new System.Text.StringBuilder();
System.Collections.IEnumerator Rec()
{
    float t0 = UnityEngine.Time.time;
    while (true)
    {
        float t = UnityEngine.Time.time - t0;
        UnityEngine.Vector3 d;
        if (t < 3.5f) d = e.Dir;
        else if (t < 4.5f) { float u = (t - 3.5f) / 1.0f; d = UnityEngine.Quaternion.AngleAxis(180f * u, UnityEngine.Vector3.up) * e.Dir; }
        else d = -e.Dir;
        if (t > 8f) break;
        PipaVerse.Jogo.DirTeste = d;
        sb.AppendLine(string.Format("{0:F3} esc={1} calc={2} anim={3} clipe={4} q={5:F2} c2={6} q2={7:F1} m={8:F2} tr={9} sent={10} ang={11:F0} lat={12} spd={13:F2} fase={14:F3} facing={15:F0} giroY={16:F0}",
            t, (F("escada") as PipaVerse.EscadaDef)?.id ?? 0, j.EscadaCalculada, j.personagem ? j.personagem.Animacao : "-", j.PoseClipe, j.PoseQuadro, j.PoseClipe2, j.PoseQuadro2, j.PoseMistura, j.PoseTransicao,
            F("sentidoEscada"), F("anguloEscada"), F("lateralNaEscada"), F("speed"), F("faseLivre"), j.transform.eulerAngles.y, j.PoseGiro.eulerAngles.y));
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_teste2.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste rodando; avatar=" + (j.GetComponentInChildren<PipaVerse.PoseCalculadaGenies>(true) != null || UnityEngine.Object.FindFirstObjectByType<PipaVerse.PoseCalculadaGenies>() != null);

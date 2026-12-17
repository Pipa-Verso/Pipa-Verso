var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
PipaVerse.EscadaDef e = null; foreach (var x in PipaVerse.Escadas.Todas) if (x.id == 1461) e = x;
var cc = j.GetComponent<UnityEngine.CharacterController>(); cc.enabled = false;
j.transform.position = e.Ponto(e.sIni - 2.5f, 0f, e.baseY + 0.05f); cc.enabled = true;
var sb = new System.Text.StringBuilder(); float sTopo = e.sIni + e.piso * (e.degraus - 1);
PipaVerse.Jogo.CorrerTeste = true;
System.Collections.IEnumerator Rec()
{
    float t0 = UnityEngine.Time.time; int fase = 0; float tg = 0;
    while (UnityEngine.Time.time - t0 < 30f)
    {
        float t = UnityEngine.Time.time - t0;
        e.Local(j.Posicao, out float s, out float lat);
        UnityEngine.Vector3 d = e.Dir;
        if (fase == 0 && s > sTopo + 2.0f) { fase = 1; tg = t; }
        if (fase == 1) { float u = UnityEngine.Mathf.Clamp01((t - tg) / 0.6f); d = UnityEngine.Quaternion.AngleAxis(180f * u, UnityEngine.Vector3.up) * e.Dir; if (u >= 1f) fase = 2; }
        if (fase == 2) { d = -e.Dir; if (s < e.sIni - 2.0f) break; }
        PipaVerse.Jogo.DirTeste = d;
        sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F3} f={1} s={2:F3} px={3:F3} pz={4:F3} calc={5} peso={6:F2} q={7:F2} anim={8} clipe={9}",
            t, fase, s, j.Posicao.x, j.Posicao.z, j.EscadaCalculada, j.PosePeso, j.PoseQuadro, j.personagem ? j.personagem.Animacao : "-", j.PoseClipe));
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null; PipaVerse.Jogo.CorrerTeste = false;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_teste4.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste4 sTopo=" + sTopo + " sIni=" + e.sIni;

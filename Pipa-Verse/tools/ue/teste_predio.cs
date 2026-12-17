var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
PipaVerse.EscadaDef e = null; foreach (var x in PipaVerse.Escadas.Todas) if (x.id >= 1467 && (e == null || x.degraus > e.degraus)) e = x;
var cc = j.GetComponent<UnityEngine.CharacterController>(); cc.enabled = false;
j.transform.position = e.Ponto(e.sIni - 1.6f, 0f, e.baseY + 0.3f); cc.enabled = true;
var sb = new System.Text.StringBuilder(); float sTopo = e.sIni + e.piso * (e.degraus - 1);
System.Collections.IEnumerator Rec()
{
    float t0 = UnityEngine.Time.time; int fase = 0;
    while (UnityEngine.Time.time - t0 < 25f)
    {
        float t = UnityEngine.Time.time - t0;
        e.Local(j.Posicao, out float s, out float lat);
        if (fase == 0 && s > sTopo + 0.8f) fase = 1;
        if (fase == 1 && s < e.sIni - 1.2f) break;
        PipaVerse.Jogo.DirTeste = fase == 0 ? e.Dir : -e.Dir;
        sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2} f={1} s={2:F2} lat={3:F2} y={4:F3} calc={5} peso={6:F2} clipe={7} q={8:F1}", t, fase, s, lat, j.Posicao.y, j.EscadaCalculada, j.PosePeso, j.PoseClipe, j.PoseQuadro));
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_predio.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "escada " + e.id + " degraus=" + e.degraus + " piso=" + e.piso + " esp=" + e.espelho + " base=" + e.baseY;

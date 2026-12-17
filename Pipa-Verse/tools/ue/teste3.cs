var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
PipaVerse.EscadaDef e = null; foreach (var x in PipaVerse.Escadas.Todas) if (x.id == 1461) e = x;
UnityEngine.Transform hips = null;
var pc = UnityEngine.Object.FindFirstObjectByType<PipaVerse.PoseCalculadaGenies>();
foreach (var t in pc.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "Hips") { hips = t; break; }
if (hips == null) foreach (var t in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(UnityEngine.FindObjectsSortMode.None)) if (t.name == "Hips" && t.root.GetComponentInChildren<PipaVerse.PoseCalculadaGenies>(true) != null) { hips = t; break; }
var cc = j.GetComponent<UnityEngine.CharacterController>(); cc.enabled = false;
j.transform.position = e.Ponto(e.sIni - 0.7f, 0f, e.baseY + 0.05f); cc.enabled = true;
var sb = new System.Text.StringBuilder(); float sTopo = e.sIni + e.piso * (e.degraus - 1);
string modo = PipaVerse.Jogo.CorrerTeste ? "correr" : "andar";
System.Collections.IEnumerator Rec()
{
    float t0 = UnityEngine.Time.time; int fase = 0; float tGiro = 0;
    while (UnityEngine.Time.time - t0 < 25f)
    {
        float t = UnityEngine.Time.time - t0;
        e.Local(j.Posicao, out float s, out float lat);
        UnityEngine.Vector3 d = e.Dir;
        if (fase == 0 && s > sTopo + 1.5f) { fase = 1; tGiro = t; }
        if (fase == 1) { float u = UnityEngine.Mathf.Clamp01((t - tGiro) / 1.0f); d = UnityEngine.Quaternion.AngleAxis(180f * u, UnityEngine.Vector3.up) * e.Dir; if (u >= 1f) fase = 2; }
        if (fase == 2) { d = -e.Dir; if (s < e.sIni + 1.2f) { fase = 3; tGiro = t; } }
        if (fase == 3) { float u = UnityEngine.Mathf.Clamp01((t - tGiro) / 1.0f); d = UnityEngine.Quaternion.AngleAxis(-180f * u, UnityEngine.Vector3.up) * (-e.Dir); if (u >= 1f) fase = 4; }
        if (fase == 4) { d = e.Dir; if (t - tGiro > 3f) break; }
        PipaVerse.Jogo.DirTeste = d;
        var h = hips != null ? hips.position : UnityEngine.Vector3.zero;
        sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F3} f={1} s={2:F3} y={3:F3} hx={4:F3} hy={5:F3} hz={6:F3} calc={7} peso={8:F2} clipe={9} px={10:F3} pz={11:F3}",
            t, fase, s, j.Posicao.y, h.x, h.y, h.z, j.EscadaCalculada, j.PosePeso, j.PoseClipe, j.Posicao.x, j.Posicao.z));
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_teste3.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste3; hips=" + (hips != null) + " sTopo=" + sTopo + " topo=" + e.Topo;

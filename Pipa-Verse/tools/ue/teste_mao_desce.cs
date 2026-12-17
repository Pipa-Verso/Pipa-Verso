var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
var ctl = j.GetComponent<PipaVerse.EscadaMaoControle>();
PipaVerse.EscadaMaoDef e = null; foreach (var x in PipaVerse.EscadasMao.Todas) if (x.id == 4002) e = x;
var n = e.Normal; var pes = e.Pe - n * 0.45f; pes.y = e.topo + 0.05f;
j.Teleportar(pes); j.facing = PipaVerse.Tri.YawDe(n);
var sb = new System.Text.StringBuilder($"escada {e.id} topo={e.topo:F2} chao={e.chao:F2} degraus={e.degraus}\n");
UnityEngine.Transform pe1 = null, mao1 = null;
foreach (var t in j.GetComponentsInChildren<UnityEngine.Transform>(true)) { if (t.name == "LeftFoot") pe1 = t; if (t.name == "RightHand") mao1 = t; }
System.Collections.IEnumerator Rec()
{
    float t0 = UnityEngine.Time.time, ult = -1f;
    PipaVerse.Jogo.DirTeste = n;
    while (UnityEngine.Time.time - t0 < 40f)
    {
        float t = UnityEngine.Time.time - t0;
        if (t - ult >= 0.25f)
        {
            ult = t;
            sb.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:F2} ativo={1} clipe={2} q={3:F1} y={4:F2} peso={5:F2} pe={6} mao={7}", t, ctl.Ativo, j.PoseClipe, j.PoseQuadro, j.Posicao.y, j.PosePeso,
                pe1 != null ? pe1.position.ToString("F2") : "-", mao1 != null ? mao1.position.ToString("F2") : "-"));
        }
        if (t > 3f && !ctl.Ativo && j.Posicao.y < e.chao + 0.3f) { sb.AppendLine($"FIM embaixo: {j.Posicao:F2}"); break; }
        yield return null;
    }
    PipaVerse.Jogo.DirTeste = null;
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_mao_desce.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste " + e.id;

var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogador>();
PipaVerse.Morador alvo = null; int total = 0;
foreach (var m in UnityEngine.Object.FindObjectsByType<PipaVerse.Morador>(UnityEngine.FindObjectsSortMode.None))
{
    total++;
    if (alvo != null || !m.Parado || m.NoBanco || m.GetComponent<PipaVerse.VarredorPraca>() != null) continue;
    var p = m.GetComponent<PipaVerse.Personagem>(); if (p == null || p.Animator == null) continue;
    alvo = m;
}
if (alvo == null) return "nenhum morador: total " + total;
var sb = new System.Text.StringBuilder("alvo " + alvo.name + " parado=" + alvo.Parado + " total " + total + "\n");
System.Collections.IEnumerator Rec()
{
    var fr = alvo.transform.forward; fr.y = 0; fr.Normalize();
    j.Teleportar(alvo.transform.position + fr * 0.8f + UnityEngine.Vector3.up * 0.05f);
    j.facing = PipaVerse.Tri.YawDe(-fr); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
    yield return new UnityEngine.WaitForSeconds(0.6f);
    j.facing = PipaVerse.Tri.YawDe(-fr); j.transform.rotation = PipaVerse.Tri.Rot(j.facing);
    var an = alvo.GetComponent<PipaVerse.Personagem>().Animator;
    sb.AppendLine($"inicio jog={j.Posicao:F2} npc={alvo.transform.position:F2} dist={(j.Posicao - alvo.transform.position).magnitude:F2}");
    float t0 = UnityEngine.Time.time, ult = -1; int fase = 0;
    while (UnityEngine.Time.time - t0 < 9f)
    {
        float t = UnityEngine.Time.time - t0;
        if (fase == 0) { PipaVerse.Jogo.SocoTeste = true; fase = 1; sb.AppendLine("soco"); }
        else if (fase == 1 && t > 0.25f) { PipaVerse.Jogo.SocoTeste = true; fase = 2; sb.AppendLine("2º soco"); }
        else if (fase == 2 && t > 1.6f) { var dd = alvo.transform.position - j.Posicao; dd.y = 0; j.Teleportar(alvo.transform.position - dd.normalized * 0.85f + UnityEngine.Vector3.up * 0.05f); j.facing = PipaVerse.Tri.YawDe(dd); PipaVerse.Jogo.ChuteTeste = true; fase = 3; sb.AppendLine("chute"); }
        var r = alvo.GetComponent<PipaVerse.ReacaoNpc>();
        if (t - ult >= 0.2f)
        {
            ult = t;
            var hips = an.isHuman ? an.GetBoneTransform(UnityEngine.HumanBodyBones.Hips) : null;
            sb.AppendLine($"{t:F2} jog={j.PoseClipe}:{j.PoseQuadro:F0} npc={(r != null ? (r.Ativo ? r.Clipe + ":" + r.Tempo.ToString("F2") : "parado") : "-")} human={an.isHuman} quadrilY={(hips != null ? (hips.position.y - alvo.transform.position.y).ToString("F2") : "?")} pos={alvo.transform.position:F2}");
        }
        yield return null;
    }
    { var dj = j.Posicao - alvo.transform.position; dj.y = 0; sb.AppendLine($"FIM npc={alvo.transform.position:F2} angulo_para_jogador={UnityEngine.Vector3.Angle(alvo.transform.forward, dj):F0}"); }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_reacao.txt", sb.ToString());
}
j.StartCoroutine(Rec());
return "teste " + alvo.name;

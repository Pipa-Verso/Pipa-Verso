using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bike/";
    System.IO.Directory.CreateDirectory(F);
    Animator an = null;
    foreach (var a in j.GetComponentsInChildren<Animator>()) if (a.isHuman && a.GetBoneTransform(HumanBodyBones.LeftToes) != null && a.gameObject.activeInHierarchy) an = a;
    System.Collections.IEnumerator Rec()
    {
        var b = GameObject.Find("Bicicleta_inicio");
        if (pd.Ativo) { pd.AlternarMontar(true); yield return new WaitForSeconds(0.5f); }
        j.Teleportar(b.transform.position - b.transform.right * 0.8f);
        yield return new WaitForSeconds(0.5f);
        bool m = pd.AlternarMontar(true); sb.AppendLine($"montou={m} ativo={pd.Ativo}");
        float t0 = Time.time, ult = -1; int foto = 0;
        while (Time.time - t0 < 9f)
        {
            float t = Time.time - t0;
            PipaVerse.Pedalar.FrenteTeste = t < 5f ? 1f : -1f; PipaVerse.Pedalar.LadoTeste = t > 2.5f && t < 4f ? 1f : 0f;
            if (t - ult > 0.25f)
            {
                yield return new WaitForEndOfFrame();   // mede depois do LateUpdate (a pose do Blender é aplicada lá)
                ult = t; var bk = b.transform; string pe = "";
                if (an != null)
                {
                    var pl = bk.Find("Crankset/Pendal_Left"); var pr = bk.Find("Crankset/Pendal_R");
                    var tl = an.GetBoneTransform(HumanBodyBones.LeftToes); var tr = an.GetBoneTransform(HumanBodyBones.RightToes);
                    if (pl && pr && tl && tr) pe = $" ponta-péE→pedal {Vector3.Distance(tl.position, pl.TransformPoint(new Vector3(-0.042f, 0.035f, 0))) * 100:F1}cm ponta-péD→pedal {Vector3.Distance(tr.position, pr.TransformPoint(new Vector3(0.042f, 0.035f, 0))) * 100:F1}cm";
                }
                sb.AppendLine($"{t:F2} clipe={j.PoseClipe} q={j.PoseQuadro:F1} pos={j.Posicao:F2} bike={bk.position:F2} yaw={bk.eulerAngles.y:F0} roll={bk.eulerAngles.z:F0}" + pe);
                if (foto < 6 && (int)(t / 1.5f) == foto) { ScreenCapture.CaptureScreenshot(F + $"bike_{foto:00}.png"); foto++; }
            }
            yield return null;
        }
        PipaVerse.Pedalar.FrenteTeste = 0f; PipaVerse.Pedalar.LadoTeste = 0f;
        yield return new WaitForSeconds(1.5f);
        pd.AlternarMontar(true); sb.AppendLine($"desmontou ativo={pd.Ativo} pos={j.Posicao:F2} congelado={j.congelado}");
        PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null;
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_bike.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "teste bike iniciado (avatar animator " + (an != null ? an.name : "nenhum") + ")";
} }

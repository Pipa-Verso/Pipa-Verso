using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
    System.IO.Directory.CreateDirectory(F);
    Animator an = null;
    foreach (var a in j.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.LeftToes) != null) an = a;
    System.Collections.IEnumerator Rec()
    {
        var b = GameObject.Find("BMX_Azul_inicio"); var bk = b.transform;
        Transform pE = null, pD = null;
        foreach (Transform c in bk) if (c.name.StartsWith("Pedal")) { var x = bk.InverseTransformPoint(c.GetComponent<Renderer>().bounds.center).x; if (x < 0) pE = c; else pD = c; }
        if (pd.Ativo) { pd.AlternarMontar(false); yield return new WaitForSeconds(0.5f); }
        j.Teleportar(bk.position - bk.right * 0.8f); yield return new WaitForSeconds(0.5f);
        sb.AppendLine($"distância até a bike {pd.DistanciaBike():F2} m; montou={pd.AlternarMontar(true)}");
        float t0 = Time.time, ult = -1; int foto = 0;
        while (Time.time - t0 < 12f)
        {
            float t = Time.time - t0;
            PipaVerse.Pedalar.FrenteTeste = t < 9f ? 1f : 0f; PipaVerse.Pedalar.CorrerTeste = t > 4.5f; PipaVerse.Pedalar.LadoTeste = t > 7f && t < 8f ? 1f : 0f;
            if (t - ult > 0.4f)
            {
                ult = t; yield return new WaitForEndOfFrame();
                var tl = an.GetBoneTransform(HumanBodyBones.LeftToes); var tr = an.GetBoneTransform(HumanBodyBones.RightToes);
                Vector3 topo(Transform p) => p.GetComponent<Renderer>().bounds.center + bk.up * 0.035f;
                sb.AppendLine($"{t:F1} clipe={j.PoseClipe} q={j.PoseQuadro:F1} mistura={j.PoseMistura:F2} pos={j.Posicao:F1} ponta-péE→pedal {Vector3.Distance(tl.position, topo(pE)) * 100:F1}cm ponta-péD→pedal {Vector3.Distance(tr.position, topo(pD)) * 100:F1}cm");
                if (foto < 4 && (t > 2f && foto == 0 || t > 6.5f && foto == 1 || t > 7.5f && foto == 2 || t > 11f && foto == 3)) { ScreenCapture.CaptureScreenshot(F + $"bmx_{foto:00}.png"); foto++; }
            }
            yield return null;
        }
        PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null; PipaVerse.Pedalar.CorrerTeste = null;
        pd.AlternarMontar(false); sb.AppendLine($"desceu: ativo={pd.Ativo}");
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_bmx.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "teste BMX iniciado";
} }

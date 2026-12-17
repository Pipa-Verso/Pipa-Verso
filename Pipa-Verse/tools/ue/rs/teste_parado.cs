using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bike/";
    Animator an = null;
    foreach (var a in j.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.LeftToes) != null) an = a;
    System.Collections.IEnumerator Rec()
    {
        var b = GameObject.Find("Bicicleta_inicio");
        if (pd.Ativo) { pd.AlternarMontar(false); yield return new WaitForSeconds(0.5f); }
        j.Teleportar(b.transform.position - b.transform.right * 0.8f);
        yield return new WaitForSeconds(0.5f);
        sb.AppendLine($"perto: distância bike {pd.DistanciaBike():F2} m");
        pd.AlternarMontar(true);
        float t0 = Time.time, ult = -1; int foto = 0;
        while (Time.time - t0 < 9f)
        {
            float t = Time.time - t0;
            PipaVerse.Pedalar.FrenteTeste = t > 2f && t < 4.5f ? 1f : 0f; PipaVerse.Pedalar.LadoTeste = 0f;
            if (t - ult > 0.3f)
            {
                ult = t; yield return new WaitForEndOfFrame();
                var bk = b.transform; var tl = an.GetBoneTransform(HumanBodyBones.LeftToes); var tr = an.GetBoneTransform(HumanBodyBones.RightToes);
                float yE = tl.position.y - j.Posicao.y, yD = tr.position.y - j.Posicao.y;
                sb.AppendLine($"{t:F2} clipe={j.PoseClipe} q={j.PoseQuadro:F1} mistura={j.PoseMistura:F2} roll={Mathf.DeltaAngle(0, bk.eulerAngles.z):F1} pontas pé E {yE*100:F1}cm D {yD*100:F1}cm (no chão ~1,4)");
                if (foto < 3 && (t > 1.2f && foto == 0 || t > 3.2f && foto == 1 || t > 7f && foto == 2)) { ScreenCapture.CaptureScreenshot(F + $"parado_{foto:00}.png"); foto++; }
            }
            yield return null;
        }
        PipaVerse.Pedalar.FrenteTeste = null; PipaVerse.Pedalar.LadoTeste = null;
        pd.AlternarMontar(false); sb.AppendLine($"desceu: ativo={pd.Ativo} congelado={j.congelado}");
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_parado.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "teste parado iniciado";
} }

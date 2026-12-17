using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
    var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder(); string F = "D:/Pipa Verse/Pipa-Verse/tools/ue/fotos_bmx/";
    System.IO.Directory.CreateDirectory(F);
    Animator an = null;
    foreach (var a in j.GetComponentsInChildren<Animator>()) if (a.isHuman && a.gameObject.activeInHierarchy && a.GetBoneTransform(HumanBodyBones.LeftToes) != null) an = a;
    System.Collections.IEnumerator Rec()
    {
        var bk = GameObject.Find("BMX_Azul_inicio").transform;
        if (pd.Ativo) { pd.Desmontar(); yield return new WaitForSeconds(0.5f); }
        j.Teleportar(bk.position - bk.right * 0.8f); yield return new WaitForSeconds(0.6f);
        sb.AppendLine($"bike parada: incl={Mathf.DeltaAngle(0, bk.eulerAngles.z):F1}° dist={pd.DistanciaBike():F2} montou={pd.AlternarMontar(true)}");
        float t0 = Time.time, ult = -1; int foto = 0;
        while (Time.time - t0 < 12f)
        {
            float t = Time.time - t0;
            PipaVerse.Pedalar.FrenteTeste = t > 3.5f && t < 6.5f ? 1f : 0f;
            if (t > 8f && foto < 99 && pd.Ativo && !pd.Animando && t < 8.1f) pd.AlternarMontar(false);
            if (t - ult > 0.2f)
            {
                ult = t; yield return new WaitForEndOfFrame();
                var h = an.GetBoneTransform(HumanBodyBones.Hips); var tl = an.GetBoneTransform(HumanBodyBones.LeftToes); var tr = an.GetBoneTransform(HumanBodyBones.RightToes);
                var fl = an.GetBoneTransform(HumanBodyBones.LeftFoot); var fr = an.GetBoneTransform(HumanBodyBones.RightFoot);
                var hl = bk.InverseTransformPoint(h.position);
                float yb = bk.position.y;
                sb.AppendLine($"{t:F1} ativo={pd.Ativo} anim={pd.Animando} clipe={j.PoseClipe} q={j.PoseQuadro:F1} peso={j.PesoCena:F2} bikeIncl={Mathf.DeltaAngle(0, bk.eulerAngles.z):F1} quadril(bike)=({hl.x:F2},{hl.y:F2},{hl.z:F2}) pésAlt E={fl.position.y - yb:F3}/{tl.position.y - yb:F3} D={fr.position.y - yb:F3}/{tr.position.y - yb:F3} jog={j.transform.position - bk.position:F2}");
                if (foto < 8 && t > new float[] { 0.1f, 0.5f, 0.75f, 1.1f, 2.5f, 5f, 9.3f, 11f }[foto]) { ScreenCapture.CaptureScreenshot(F + $"montar_{foto:00}.png"); foto++; }
            }
            yield return null;
        }
        PipaVerse.Pedalar.FrenteTeste = null;
        sb.AppendLine($"fim: ativo={pd.Ativo} bikeIncl={Mathf.DeltaAngle(0, bk.eulerAngles.z):F1} jog-bike={j.transform.position - bk.position:F2}");
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_montar_bmx.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "teste montar BMX iniciado";
} }

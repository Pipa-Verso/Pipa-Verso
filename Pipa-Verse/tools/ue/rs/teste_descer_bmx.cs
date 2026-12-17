using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder();
    System.Collections.IEnumerator Rec()
    {
        var bk = GameObject.Find("BMX_Azul_inicio").transform; var col = bk.GetComponent<Collider>();
        if (pd.Ativo) { pd.Desmontar(); yield return new WaitForSeconds(0.5f); }
        j.Teleportar(bk.position - bk.right * 0.8f); yield return new WaitForSeconds(0.6f);
        sb.AppendLine($"montou={pd.AlternarMontar(true)}"); yield return new WaitForSeconds(2.2f);
        sb.AppendLine($"montando ainda={pd.Animando} E agora usou={pd.AlternarMontar(false)} (ignorado durante o montar)");
        yield return new WaitForSeconds(1.5f);
        sb.AppendLine($"parado: anim={pd.Animando} clipe={j.PoseClipe}; E={pd.AlternarMontar(false)}");
        yield return new WaitForSeconds(2.0f);
        for (int i = 0; i < 6; i++)
        {
            var off = Quaternion.Inverse(Quaternion.Euler(0, bk.eulerAngles.y, 0)) * (j.transform.position - bk.position);
            sb.AppendLine($"+{i * 0.25f:F2}s ativo={pd.Ativo} jogador(local bike)=({off.x:F2},{off.z:F2}) colisor={col.enabled} incl={Mathf.DeltaAngle(0, bk.eulerAngles.z):F1}");
            yield return new WaitForSeconds(0.25f);
        }
        j.Teleportar(bk.position - bk.right * 2f); yield return new WaitForSeconds(0.3f);
        sb.AppendLine($"afastado 2 m: colisor={col.enabled}");
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_descer_bmx.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "ok";
} }

using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pd = j.GetComponent<PipaVerse.Pedalar>(); var sb = new System.Text.StringBuilder();
    System.Collections.IEnumerator Rec()
    {
        var b = GameObject.Find("BMX_Azul_inicio"); var bk = b.transform;
        if (pd.Ativo) { pd.AlternarMontar(false); yield return new WaitForSeconds(0.5f); }
        j.Teleportar(bk.position - bk.right * 0.8f); yield return new WaitForSeconds(0.5f);
        pd.AlternarMontar(true);
        float t0 = Time.time;
        while (Time.time - t0 < 5f)
        {
            PipaVerse.Pedalar.FrenteTeste = 1f;
            yield return new WaitForSeconds(0.5f);
            var cam = Camera.main.transform;
            sb.AppendLine($"{Time.time - t0:F1} jogador {j.Posicao:F1} bike {bk.position:F1} câmera {cam.position:F1} dist {Vector3.Distance(cam.position, j.Posicao):F1}");
        }
        PipaVerse.Pedalar.FrenteTeste = null; pd.AlternarMontar(false);
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_cam_bmx.txt", sb.ToString());
    }
    j.StartCoroutine(Rec()); return "ok";
} }

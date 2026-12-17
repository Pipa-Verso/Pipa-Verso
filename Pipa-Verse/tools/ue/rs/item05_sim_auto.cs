// Item 5 (29/10/2026): mede o piloto automatico da pipa em MODO DE EDICAO (sem Play, nao salva cena).
// Simula a Pipa com o mesmo Vento: (A) sem comando, piloto desligado (como era); (B) sem comando, piloto ligado;
// (C) piloto ligado + clique esquerdo (puxada) com o mouse para a direita por 1 s, depois solta.
using UnityEngine;
using PipaVerse;
using System.Text;

public static class Script
{
    static float Az(Pipa p, Vento v, Vector3 mao)
    {
        var h = p.position - mao; h.y = 0f;
        return Vector3.SignedAngle(v.DirecaoBase(), h, Vector3.up);
    }

    static string Rodar(string nome, bool auto, float rajadas, bool clique, StringBuilder sb)
    {
        var v = new Vento { rajadas = rajadas };
        var p = new Pipa(v, Color.red);
        var mao = new Vector3(0f, 600f, 0f);   // bem acima de tudo: nenhum colisor no caminho
        var c = new ControlesPipa();
        const float dt = 1f / 60f;
        p.Lancar(mao);
        float t = 0f, azMin = 999f, azMax = -999f, hMin = 999f, hMax = -999f, soma = 0f, soma2 = 0f; int n = 0;
        float azAntesClique = 0f, azFimClique = 0f, azDepois = 0f, deriva = 0f;
        var linha = new StringBuilder();
        for (int i = 0; i < 60 * 70; i++)
        {
            t = i * dt;
            c.pull = false; c.baixar = false; c.steer = 0f;
            c.release = t < 10f;                    // 10 s soltando linha (sobe a ~40 m)
            if (clique && t >= 40f && t < 41f) { c.baixar = true; c.steer = 0.8f; }   // clique + mouse para a direita
            p.automatico = auto;
            v.Update(dt);
            p.Update(dt, mao, c);
            float az = Az(p, v, mao), alt = p.AlturaAcimaDaMao();
            if (i % 120 == 0) linha.Append($"{t:0}s:{az:0.0}°/{alt:0.0}m ");
            if (t >= 15f && t < 40f)
            {
                azMin = Mathf.Min(azMin, az); azMax = Mathf.Max(azMax, az); hMin = Mathf.Min(hMin, alt); hMax = Mathf.Max(hMax, alt);
                soma += az; soma2 += az * az; n++;
            }
            if (Mathf.Abs(t - 39.98f) < 0.01f) azAntesClique = az;
            if (Mathf.Abs(t - 41f) < 0.01f) azFimClique = az;
            if (t >= 45f) { deriva = Mathf.Max(deriva, Mathf.Abs(az - azDepois)); }
            if (Mathf.Abs(t - 45f) < 0.01f) { azDepois = az; deriva = 0f; }
        }
        float media = soma / n, dp = Mathf.Sqrt(Mathf.Max(0f, soma2 / n - media * media));
        string r = $"[{nome}] estado={p.state} linha={p.lineLength:0.0}m  15–40 s sem comando: lado {azMin:0.0}°…{azMax:0.0}° (faixa {azMax - azMin:0.0}°, desvio {dp:0.00}°), altura {hMin:0.0}…{hMax:0.0} m";
        if (clique) r += $"\n    clique 40–41 s: lado {azAntesClique:0.0}° → {azFimClique:0.0}° ; 45 s = {azDepois:0.0}° ; deriva 45–70 s = {deriva:0.0}° ; altura final {p.AlturaAcimaDaMao():0.0} m";
        sb.AppendLine(r);
        sb.AppendLine("    " + linha);
        Object.DestroyImmediate(p.Linha.transform.parent.gameObject);
        return r;
    }

    public static string Run()
    {
        if (UnityEditor.EditorApplication.isPlaying) return "EM PLAY: nao rodei";
        var sb = new StringBuilder();
        foreach (float raj in new[] { 0.25f, 0.5f })
        {
            sb.AppendLine($"=== rajadas {raj}");
            Rodar("A sem piloto (antes)", false, raj, false, sb);
            Rodar("B piloto automatico", true, raj, false, sb);
            Rodar("C piloto + clique p/ direita", true, raj, true, sb);
            Rodar("D sem piloto + clique p/ direita", false, raj, true, sb);
        }
        int sobras = 0;
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (go.name == "Pipa" && go.GetComponentInChildren<LineRenderer>() != null && go.transform.position == Vector3.zero) sobras++;
        sb.AppendLine($"objetos Pipa de teste sobrando na cena: {sobras}");
        System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item05_pipa_automatico/medicao_" + (System.DateTime.Now.ToString("HHmmss")) + ".txt", sb.ToString());
        return sb.ToString();
    }
}

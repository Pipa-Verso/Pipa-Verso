// 11/11/2026 (agente item 10): pulo no quarto. Corrotina no próprio Jogo (sem câmera nova): encosta o jogador numa parede, de frente
// para ela, aperta o pulo 6 vezes (Jogo.PularTeste, o mesmo caminho do Espaço) e mede a posição a cada quadro. No quarto: Y e XZ
// não podem mudar. Depois (só no quarto) chama o TentarEscalar direto (o que o Espaço fazia antes) para mostrar a causa.
// Na cidade: de costas para a parede (espaço livre), o pulo tem que subir ~0,9 m. Saída em production/qa/evidence/quarto-sem-pulo-2026-11-11/.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
public static class Script
{
    const string PASTA = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/quarto-sem-pulo-2026-11-11";
    static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        var jog = PipaVerse.Jogador.Atual ?? Object.FindFirstObjectByType<PipaVerse.Jogador>();
        if (j == null || jog == null) return "sem jogo/jogador";
        Directory.CreateDirectory(PASTA);
        string rotulo = File.Exists(PASTA + "/_rotulo.txt") ? File.ReadAllText(PASTA + "/_rotulo.txt").Trim() : "teste";
        j.StartCoroutine(Teste(j, jog, rotulo));
        return "teste iniciado: " + rotulo;
    }

    static bool Quarto(PipaVerse.Jogo j)
    {
        var p = typeof(PipaVerse.Jogo).GetProperty("SemPuloNoQuarto", BF);
        return p != null && (bool)p.GetValue(j);
    }

    static IEnumerator Teste(PipaVerse.Jogo j, PipaVerse.Jogador jog, string rotulo)
    {
        var sb = new StringBuilder();
        string arq = PASTA + "/" + rotulo + ".txt";
        void L(string s) { sb.AppendLine(s); Debug.Log("[i10] " + s); File.WriteAllText(arq, sb.ToString(), Encoding.UTF8); }
        bool quarto = Quarto(j);
        var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var sala = typeof(PipaVerse.Jogo).GetField("salaPrologo", BF)?.GetValue(j) as Transform;
        L($"{System.DateTime.Now:HH:mm:ss} {rotulo} | cena {cena} | sala {(sala != null ? sala.name : "-")} | SemPuloNoQuarto {quarto} | prólogo {j.EmPrologo}");

        // parede mais próxima (16 direções, a 1,0 m do chão)
        var p0 = jog.Posicao; float melhor = 99f; RaycastHit achou = default;
        for (int k = 0; k < 16; k++)
        {
            float a = k * Mathf.PI / 8f; var d = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            if (Physics.Raycast(p0 + Vector3.up * 1.0f, d, out var h, 8f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)
                && new Vector2(h.normal.x, h.normal.z).magnitude > 0.9f && h.distance < melhor) { melhor = h.distance; achou = h; }
        }
        if (melhor < 99f)
        {
            var n = new Vector3(achou.normal.x, 0f, achou.normal.z).normalized;
            var pe = new Vector3(achou.point.x, p0.y, achou.point.z) + n * (jog.cc.radius + 0.10f);
            // no quarto: de frente para a parede (o caso do Eduardo); na cidade: de costas (pulo livre)
            var olhar = quarto ? -n : n;
            jog.Teleportar(pe); jog.Virar(PipaVerse.Tri.YawDe(olhar));
            L($"parede {achou.collider.name} a {melhor:F2} m; jogador posto a {jog.cc.radius + 0.10f:F2} m dela, {(quarto ? "DE FRENTE" : "de costas")}");
        }
        else L("nenhuma parede a 8 m (fica onde está)");
        yield return new WaitForSeconds(1.0f);
        PipaVerse.Jogo.DirTeste = Vector3.zero; PipaVerse.Jogo.CorrerTeste = false;
        var inicio = jog.Posicao;
        L($"início {inicio:F3} grounded {jog.grounded} semPulo {jog.semPulo}");
        float maxSobe = 0f, maxXZ = 0f; bool escalou = false, saiuDoChao = false; string animPulo = "";
        for (int pulo = 1; pulo <= 6; pulo++)
        {
            PipaVerse.Jogo.PularTeste = true;
            float sobeEste = 0f;
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                yield return null;
                var p = jog.Posicao;
                sobeEste = Mathf.Max(sobeEste, p.y - inicio.y);
                maxXZ = Mathf.Max(maxXZ, new Vector2(p.x - inicio.x, p.z - inicio.z).magnitude);
                if (jog.Escalando || (jog.GetComponent<PipaVerse.EscaladaLaje>() is PipaVerse.EscaladaLaje el && el.Ativo)) escalou = true;
                if (!jog.grounded) saiuDoChao = true;
                var anim = jog.personagem != null ? jog.personagem.Animacao : null;
                if (anim != null && anim.StartsWith("pular")) animPulo = anim;
                if (pulo == 1 && Mathf.Abs(t - 0.28f) < Time.deltaTime) ScreenCapture.CaptureScreenshot($"{PASTA}/{rotulo}_pulo1_0.28s.png");
            }
            maxSobe = Mathf.Max(maxSobe, sobeEste);
            L($"pulo {pulo}: subiu {sobeEste:F3} m | pos {jog.Posicao:F3} | grounded {jog.grounded} | semPulo {jog.semPulo}");
        }
        PipaVerse.Jogo.DirTeste = null;
        ScreenCapture.CaptureScreenshot($"{PASTA}/{rotulo}_depois_6_pulos.png");
        yield return new WaitForSeconds(0.5f);
        L($"RESUMO {rotulo}: subida máx {maxSobe:F3} m | deslocamento XZ máx {maxXZ:F3} m | saiu do chão {saiuDoChao} | escalou {escalou} | animação de pulo '{animPulo}' | " +
          $"ainda na sala {(Quarto(j) ? "sim" : "não")}");
        if (quarto)
        {
            bool ok = maxSobe < 0.02f && maxXZ < 0.02f && !escalou && !saiuDoChao && animPulo == "";
            L(ok ? "QUARTO: PASSOU (pulo não faz nada junto à parede)" : "QUARTO: FALHOU");
            // a causa: o que o Espaço fazia antes (TentarEscalar direto, sem passar pelo bloqueio)
            var tent = typeof(PipaVerse.Jogador).GetMethod("TentarEscalar", BF);
            var antes = jog.Posicao;
            bool comecou = tent != null && (bool)tent.Invoke(jog, null);
            float maxY = antes.y;
            for (float t = 0f; t < 5f; t += Time.deltaTime) { yield return null; maxY = Mathf.Max(maxY, jog.Posicao.y); if (Mathf.Abs(t - 4.5f) < Time.deltaTime) ScreenCapture.CaptureScreenshot($"{PASTA}/{rotulo}_CAUSA_TentarEscalar_sem_bloqueio.png"); }
            L($"CAUSA (TentarEscalar chamado direto, como o Espaço antes da correção): começou {comecou} | Y {antes.y:F2} → máx {maxY:F2} (+{maxY - antes.y:F2} m) | fim {jog.Posicao:F2}");
            jog.Teleportar(antes);
            yield return new WaitForSeconds(0.5f);
            L($"devolvido ao quarto: {jog.Posicao:F2}");
        }
        else
        {
            bool ok = maxSobe > 0.5f && saiuDoChao;
            L(ok ? "CIDADE: PASSOU (pulo funciona)" : "CIDADE: FALHOU");
        }
        L("FIM");
    }
}

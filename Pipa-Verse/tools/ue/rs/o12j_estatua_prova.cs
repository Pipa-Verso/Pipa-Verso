// 15/11/2026 (o12j): prova no Play da colisão nova da Estatua_Digo (malha do O12J, base exata + corpo simplificado a <= 2 cm).
// Em volta do centro do corpo (406,7; −29,5), em 8 direções:
//  - "chão": o jogador parte do chão da praça e anda (e pula) 5 s contra a base: tem de parar na base ou subir nela, sem entrar;
//  - "base": o jogador parte do degrau de cima da base (y 7,3–8,0) e anda 4 s contra o corpo: tem de encostar no corpo sem entrar
//    e sem cair do degrau.
// "Entrou" = um raio do jogador para o centro não acha a estátua (ficou dentro) ou o jogador ficou a < 0,15 m do eixo da malha.
// 1ª chamada começa; seguintes: andamento/resultado (o12j/estatua_prova.txt).
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using UnityEditor; using UnityEngine;
public static class Script
{
    const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/";
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Vector3 C = new Vector3(406.7f, 0, -29.5f);
    class Prova { public string nome; public Vector3 ini, dir; public float dur, yIni; public bool pula; public string res; public float yMax = -1e9f, yMin = 1e9f; }
    static List<Prova> provas; static int atual; static double t0, tPulo; static int fase; static StringBuilder sb; static Collider est;
    static PipaVerse.Jogador Jog() { var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); return j == null ? null : (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); }

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        string arq = DIR + "estatua_prova.txt", rod = DIR + "estatua_rodando.txt";
        if (File.Exists(rod)) return "andamento " + File.ReadAllText(rod);
        if (File.Exists(arq)) return File.ReadAllText(arq);
        if (Jog() == null) return "sem jogo";
        est = UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(c => c.name.StartsWith("Estatua_Digo"));
        if (est == null) return "Estatua_Digo sem MeshCollider carregado";
        var mesh = ((MeshCollider)est).sharedMesh; int tri = (int)mesh.GetIndexCount(0) / 3;
        int mask = PipaVerse.Tri.MascaraCenario; provas = new List<Prova>();
        for (int k = 0; k < 8; k++)
        {
            var d = Quaternion.Euler(0, k * 45 + 10, 0) * Vector3.forward;
            // degrau de cima da base
            for (float r = 3f; r < 14f; r += 0.25f)
            {
                var q = C + d * r;
                // raio de cima (60 m): o 1º toque tem de ser o degrau; raio que começa dentro do corpo (malha oca) acharia o degrau por dentro
                if (!Physics.Raycast(new Vector3(q.x, 60f, q.z), Vector3.down, out var h, 60f, mask, QueryTriggerInteraction.Ignore)) continue;
                if (h.collider != est || h.normal.y < 0.9f || h.point.y < 7.3f || h.point.y > 8.0f) continue;
                if (Physics.CheckCapsule(h.point + Vector3.up * 0.4f, h.point + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
                provas.Add(new Prova { nome = $"base {k * 45 + 10}°: encostar no corpo", ini = h.point + Vector3.up * 0.05f, dir = -d, dur = 4f, yIni = h.point.y }); break;
            }
            // chão da praça, 2 m fora da base
            for (float r = 8f; r < 26f; r += 0.25f)
            {
                var q = C + d * r;
                if (!Physics.Raycast(new Vector3(q.x, 20f, q.z), Vector3.down, out var h, 25f, mask, QueryTriggerInteraction.Ignore)) continue;
                if (h.collider == est || h.point.y > 4.2f) continue;
                var q2 = q + d * 2f;
                if (!Physics.Raycast(new Vector3(q2.x, 20f, q2.z), Vector3.down, out var h2, 25f, mask, QueryTriggerInteraction.Ignore) || h2.collider == est) continue;
                if (Physics.CheckCapsule(h2.point + Vector3.up * 0.4f, h2.point + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
                provas.Add(new Prova { nome = $"chão {k * 45 + 10}°: andar e pular contra a base", ini = h2.point + Vector3.up * 0.05f, dir = -d, dur = 8f, yIni = h2.point.y, pula = true }); break;
            }
        }
        sb = new StringBuilder($"Estatua_Digo carregada: malha {AssetDatabase.GetAssetPath(mesh)} ({tri} tri); provas {provas.Count}\n");
        File.WriteAllText(rod, "0/" + provas.Count);
        atual = -1; fase = 2; EditorApplication.update -= Passo; EditorApplication.update += Passo;
        return $"começou: {provas.Count} provas (malha da estátua com {tri} tri)";
    }

    static void Passo()
    {
        string rod = DIR + "estatua_rodando.txt";
        if (!Application.isPlaying) { EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null; try { File.Delete(rod); } catch { } return; }
        var jog = Jog(); if (jog == null) return;
        var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
        double agora = EditorApplication.timeSinceStartup; int mask = PipaVerse.Tri.MascaraCenario;
        if (fase == 2)
        {
            atual++;
            if (atual >= provas.Count)
            {
                EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null;
                sb.Insert(0, $"RESULTADO: {provas.Count(p => p.res.StartsWith("OK"))}/{provas.Count} OK\n");
                File.WriteAllText(DIR + "estatua_prova.txt", sb.ToString(), new UTF8Encoding(false)); try { File.Delete(rod); } catch { }
                return;
            }
            var p = provas[atual]; PipaVerse.Jogo.DirTeste = null;
            typeof(PipaVerse.Jogo).GetMethod("ConferirPor", F).Invoke(j, new object[] { p.ini });
            t0 = agora; fase = 0; File.WriteAllText(rod, (atual + 1) + "/" + provas.Count); return;
        }
        var pr = provas[atual]; var pos = jog.Posicao;
        if (fase == 0) { if (agora - t0 > 3.0) { PipaVerse.Jogo.DirTeste = pr.dir; t0 = agora; tPulo = agora + 1.5; fase = 1; } return; }
        pr.yMax = Mathf.Max(pr.yMax, pos.y); pr.yMin = Mathf.Min(pr.yMin, pos.y);
        if (pr.pula && agora > tPulo) { PipaVerse.Jogo.PularTeste = true; tPulo = agora + 1.2; }
        if (agora - t0 < pr.dur) return;
        PipaVerse.Jogo.DirTeste = null;
        // distância até a estátua na direção do centro, a 1 m do chão
        var o = pos + Vector3.up * 1.0f; var dc = C; dc.y = o.y; var dirC = (dc - o); dirC.y = 0; dirC.Normalize();
        bool achou = est.Raycast(new Ray(o - dirC * 0.0f, dirC), out var hh, 30f);
        float dist = achou ? hh.distance : -1f;
        bool chao = Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out var hc, 1.2f, mask, QueryTriggerInteraction.Ignore);
        float andou = Vector3.ProjectOnPlane(pos - pr.ini, Vector3.up).magnitude;
        bool dentro = !achou || Physics.OverlapSphere(o, 0.05f, mask, QueryTriggerInteraction.Ignore).Contains(est);
        bool caiu = !chao || pr.yMin < pr.yIni - (pr.pula ? 0.5f : 0.3f);
        bool encostou = achou && dist < 0.8f;
        bool subiu = pr.pula && pr.yMax > pr.yIni + 2.0f && chao;
        if (pr.pula) caiu = !chao;
        pr.res = dentro ? "ENTROU" : caiu ? "QUEDA" : subiu ? "OK (subiu na base)" : encostou ? "OK (encostou)" : "NÃO ENCOSTOU";
        sb.AppendLine($"{pr.res}\t{pr.nome}\tandou {andou:F2} m\ty ini {pr.yIni:F2} min {pr.yMin:F2} máx {pr.yMax:F2} fim {pos.y:F2}\tdistância à estátua {dist:F2} m\tchão={(chao ? hc.collider.name + " " + (pos.y - hc.point.y).ToString("F2") : "NÃO")}");
        fase = 2;
    }
}

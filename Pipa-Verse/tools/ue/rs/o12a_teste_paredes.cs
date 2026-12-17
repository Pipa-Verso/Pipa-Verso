// 12/11/2026 (o12a): prova no Play que os colisores trocados por BoxCollider seguram o jogador. Para cada bairro (Vila, Laje Nova,
// Centro, Praça do Vento) escolhe até POR_BAIRRO caixas trocadas (lista_aplicar.tsv) com chão firme na frente, põe o jogador 1,2 m
// fora da face maior, anda 2,2 s contra a caixa (Jogo.DirTeste) e confere: não entrou na caixa, não passou para o outro lado,
// não caiu. Depois anda 4 s em 4 direções a partir do meio de cada bairro e conta quedas (y baixou > 2,5 m sem estar no chão).
// 1ª chamada: começa (resposta imediata); chamadas seguintes: "andamento"/resultado (também em o12a/teste_paredes.txt).
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using UnityEditor; using UnityEngine;
public static class Script
{
    const int POR_BAIRRO = 6; const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/";
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    class Prova { public string bairro, nome, tipo; public Vector3 ini, dir; public BoxCollider bc; public float dur; public string res; public float yMin; }
    static List<Prova> provas; static int atual = -1; static double t0; static int fase; static StringBuilder sb;
    static readonly (string n, float x0, float x1, float z0, float z1)[] BAIRROS = { ("Vila", -95, 90, -110, 74), ("LajeNova", -180, 160, 208, 439), ("Centro", 203, 539, 208, 534), ("Praca", 582, 960, -88, 168) };

    static string Caminho(Transform t) { var s = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) s.Insert(0, p.name + "/"); return s.ToString(); }
    // nas cenas de setor a raiz muda: compara só "pai/objeto"
    static string Cauda(string c) { var p = c.Split('/'); return p.Length >= 2 ? p[p.Length - 2] + "/" + p[p.Length - 1] : c; }
    static PipaVerse.Jogador Jog() { var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); return j == null ? null : (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); }

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        // cada rs.sh compila um assembly novo (estáticos zerados): o andamento fica em arquivo
        if (File.Exists(DIR + "teste_rodando.txt")) return "andamento " + File.ReadAllText(DIR + "teste_rodando.txt");
        if (File.Exists(DIR + "teste_paredes.txt")) return File.ReadAllText(DIR + "teste_paredes.txt") + " (apague teste_paredes.txt para rodar de novo)";
        var jog = Jog(); if (jog == null) return "sem jogo";
        var trocados = new HashSet<string>(File.ReadAllLines(DIR + "lista_aplicar.tsv").Skip(1).Select(l => l.Split('\t')).Where(c => c.Length > 6 && (c[0] == "box" || c[0] == "boxes")).Select(c => Cauda(c[5])));
        var boxes = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(b => b.enabled && !b.isTrigger && b.attachedRigidbody == null && trocados.Contains(Cauda(Caminho(b.transform)))).ToList();
        provas = new List<Prova>(); int mask = PipaVerse.Tri.MascaraCenario;
        const string SO = "@ARG@";   // nome do bairro (só ele) ou vazio = todos
        foreach (var bz in BAIRROS)
        {
            if (SO.Length > 0 && !SO.StartsWith("@") && bz.n != SO) continue;
            int n = 0;
            foreach (var b in boxes.Where(b => { var p = b.bounds.center; return p.x > bz.x0 && p.x < bz.x1 && p.z > bz.z0 && p.z < bz.z1; }).OrderBy(b => b.GetInstanceID()))
            {
                if (n >= POR_BAIRRO) break;
                var t = b.transform; var ls = t.lossyScale; var s = Vector3.Scale(b.size, new Vector3(Mathf.Abs(ls.x), Mathf.Abs(ls.y), Mathf.Abs(ls.z)));
                if (Vector3.Dot(t.up, Vector3.up) < 0.95f || s.y < 1.0f || Mathf.Max(s.x, s.z) < 0.8f) continue;
                Vector3 eixo = s.x >= s.z ? t.forward : t.right; float meia = (s.x >= s.z ? s.z : s.x) * 0.5f;   // normal da face maior
                var c = t.TransformPoint(b.center); float baseY = c.y - s.y * 0.5f;
                foreach (var sg in new[] { 1f, -1f })
                {
                    var fora = c + eixo * sg * (meia + 1.2f);
                    if (!Physics.Raycast(new Vector3(fora.x, baseY + 2f, fora.z), Vector3.down, out var h, 4f, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (h.point.y < baseY - 1f || h.point.y > baseY + 0.6f || h.normal.y < 0.85f) continue;
                    var ini = h.point + Vector3.up * 0.05f; var dir = -eixo * sg; dir.y = 0; dir.Normalize();
                    if (Physics.CheckCapsule(ini + Vector3.up * 0.4f, ini + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(ini + Vector3.up * 0.9f, dir, out var hp, 3f, mask, QueryTriggerInteraction.Ignore) || hp.collider != b) continue;
                    if (c.y + s.y * 0.5f - ini.y < 1.0f) continue;   // baixo demais: o jogador sobe por cima, não é teste de parede
                    provas.Add(new Prova { bairro = bz.n, nome = Caminho(t), tipo = "parede", ini = ini, dir = dir, bc = b, dur = 2.2f }); n++; break;
                }
            }
            var meio = new Vector3((bz.x0 + bz.x1) * 0.5f, 60f, (bz.z0 + bz.z1) * 0.5f);
            if (Physics.Raycast(meio, Vector3.down, out var hm, 120f, mask, QueryTriggerInteraction.Ignore))
                foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                    provas.Add(new Prova { bairro = bz.n, nome = "andar " + d, tipo = "andar", ini = hm.point + Vector3.up * 0.1f, dir = d, dur = 4f });
        }
        sb = new StringBuilder($"caixas trocadas ativas nesta carga: {boxes.Count}; provas: {provas.Count}\n");
        File.WriteAllText(DIR + "teste_rodando.txt", "0/" + provas.Count);
        atual = -1; fase = 0; EditorApplication.update -= Passo; EditorApplication.update += Passo;
        return $"começou: {provas.Count} provas ({provas.Count(p => p.tipo == "parede")} de parede)";
    }

    static void Passo()
    {
        if (!Application.isPlaying) { EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null; try { File.Delete(DIR + "teste_rodando.txt"); } catch { } return; }
        var jog = Jog(); if (jog == null) return;
        double agora = EditorApplication.timeSinceStartup;
        if (atual < 0 || fase == 2)
        {
            atual++; fase = 0;
            if (atual >= provas.Count)
            {
                EditorApplication.update -= Passo; PipaVerse.Jogo.DirTeste = null;
                int ok = provas.Count(p => p.res.StartsWith("OK"));
                sb.Insert(0, $"RESULTADO: {ok}/{provas.Count} OK\n"); File.WriteAllText(DIR + "teste_paredes.txt", sb.ToString(), new UTF8Encoding(false)); return;
            }
            File.WriteAllText(DIR + "teste_rodando.txt", atual + "/" + provas.Count);
            var p = provas[atual]; PipaVerse.Jogo.DirTeste = null; jog.Teleportar(p.ini); p.yMin = p.ini.y; t0 = agora; return;
        }
        var pr = provas[atual]; pr.yMin = Mathf.Min(pr.yMin, jog.Posicao.y);
        if (fase == 0 && agora - t0 > 0.6) { PipaVerse.Jogo.DirTeste = pr.dir; t0 = agora; fase = 1; return; }
        if (fase == 1 && agora - t0 > pr.dur)
        {
            PipaVerse.Jogo.DirTeste = null; var pos = jog.Posicao; string r;
            bool caiu = pr.yMin < pr.ini.y - 2.5f;
            if (pr.tipo == "parede")
            {
                var bc = pr.bc; var c = bc.transform.TransformPoint(bc.center);
                var quadril = pos + Vector3.up * 0.9f; var maisPerto = bc.ClosestPoint(quadril);
                bool dentro = (maisPerto - quadril).sqrMagnitude < 1e-6f;
                bool passou = Vector3.Dot(pos - c, pr.dir) > 0f && Vector3.Dot(pr.ini - c, pr.dir) < 0f && !dentro && (pos.y - pr.ini.y) < 0.5f;
                float andou = Vector3.Dot(pos - pr.ini, pr.dir);
                r = dentro ? "FALHA dentro da caixa" : passou ? "FALHA atravessou" : caiu ? "FALHA caiu" : $"OK parou a {Vector3.Distance(maisPerto, quadril):F2} m da caixa (andou {andou:F2} m, subiu {pos.y - pr.ini.y:F2})";
            }
            else r = caiu ? $"FALHA caiu (y {pr.ini.y:F1} -> {pr.yMin:F1})" : $"OK andou {Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(pr.ini.x, 0, pr.ini.z)):F1} m, y {pr.ini.y:F2}->{pos.y:F2} chao={jog.grounded}";
            pr.res = r; sb.AppendLine($"{pr.bairro}\t{pr.tipo}\t{r}\t{pr.nome}");
            fase = 2;
        }
    }
}

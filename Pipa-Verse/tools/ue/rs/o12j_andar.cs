// 15/11/2026 (o12j): prova no Play (cidade por setores) das colisões novas de rua/calçada/meio-fio (malhas *_col_o12j).
// ARG = nome do bairro (Vila, LajeNova, Centro, Praca, Arena). Acha os MeshColliders carregados com malha _col_o12j no bairro;
// em cada um (até 4) procura um ponto de chão e um meio-fio (degrau de 8–30 cm a ≤ 1,2 m), põe o jogador lá e anda 3 s em
// 4 direções (Jogo.DirTeste) + 3 s atravessando o meio-fio (subindo e descendo). Mede: queda (y abaixo do chão original
// − 0,5 m ou nada embaixo), preso (andou < 0,3 m sem parede na frente), chão embaixo no fim (raio ≤ 0,4 m).
// 1ª chamada: começa; seguintes: "andamento"/resultado (o12j/andar_<bairro>.txt). Não grava nada no projeto.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using UnityEditor; using UnityEngine;
public static class Script
{
    const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12j/";
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static readonly Dictionary<string, (float x0, float x1, float z0, float z1)> BAIRROS = new Dictionary<string, (float, float, float, float)> {
        { "Vila", (-95, 90, -110, 74) }, { "LajeNova", (-180, 160, 208, 439) }, { "Centro", (203, 539, 208, 534) }, { "Praca", (582, 960, -88, 168) }, { "Arena", (230, 520, -110, 170) } };
    class Prova { public string nome; public Vector3 ini, dir; public float dur, chaoY; public string res; public float yMin = 1e9f; public Vector3 fim; }
    static List<Prova> provas; static int atual; static double t0; static int fase; static StringBuilder sb; static string bairro, rotuloS;
    static PipaVerse.Jogador Jog() { var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>(); return j == null ? null : (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", F).GetValue(j); }

    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var argv = "@ARG@".Split('|'); bairro = argv[0]; string filtro = argv.Length > 1 ? argv[1] : ""; string rotulo = bairro + (filtro.Length > 0 ? "_" + filtro : "");
        string arq = DIR + "andar_" + rotulo + ".txt", rod = DIR + "andar_rodando.txt";
        if (File.Exists(rod)) return "andamento " + File.ReadAllText(rod);
        if (File.Exists(arq)) return File.ReadAllText(arq);
        var jog = Jog(); if (jog == null) return "sem jogo";
        var bz = BAIRROS[bairro]; int mask = PipaVerse.Tri.MascaraCenario;
        var meus = new HashSet<string>(AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/PipaVerse/Otimizado/ColisaoO12J" }));
        bool Meu(Mesh m) { var p = AssetDatabase.GetAssetPath(m); if (p.Contains("ColisaoO12J")) return true; var n = Path.GetFileName(p); return n.Length > 32 && meus.Contains(n.Substring(0, 32)); }
        var cols = UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(c => c.enabled && c.sharedMesh != null && Meu(c.sharedMesh)).ToList();
        var noBairro = cols.Where(c => { var b0 = c.bounds; return b0.max.x > bz.x0 && b0.min.x < bz.x1 && b0.max.z > bz.z0 && b0.min.z < bz.z1; }).ToList();
        provas = new List<Prova>(); var rnd = new System.Random(7);
        foreach (var c in noBairro.Where(c => c.bounds.size.x * c.bounds.size.z > 50f && (filtro.Length == 0 || c.name.Contains(filtro))).OrderByDescending(c => c.bounds.size.x * c.bounds.size.z).Take(5))
        {
            var b = c.bounds; int achou = 0, meio = 0;
            for (int i = 0; i < 20000 && (achou < 1 || meio < 1); i++)
            {
                var x = Mathf.Lerp(Mathf.Max(b.min.x, bz.x0), Mathf.Min(b.max.x, bz.x1), (float)rnd.NextDouble()); var z = Mathf.Lerp(Mathf.Max(b.min.z, bz.z0), Mathf.Min(b.max.z, bz.z1), (float)rnd.NextDouble());
                if (!Physics.Raycast(new Vector3(x, b.max.y + 3, z), Vector3.down, out var h, b.size.y + 6, mask, QueryTriggerInteraction.Ignore)) continue;
                if (h.collider != c || h.normal.y < 0.9f) continue;
                if (Physics.CheckCapsule(h.point + Vector3.up * 0.4f, h.point + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
                // meio-fio perto: degrau de 8–30 cm a até 1,2 m numa das 8 direções
                if (meio < 1)
                    for (int k = 0; k < 8; k++)
                    {
                        var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward;
                        var q = h.point + d * 1.0f;
                        if (!Physics.Raycast(new Vector3(q.x, h.point.y + 1.5f, q.z), Vector3.down, out var h2, 3f, mask, QueryTriggerInteraction.Ignore)) continue;
                        float dy = h2.point.y - h.point.y;
                        if (Mathf.Abs(dy) >= 0.08f && Mathf.Abs(dy) <= 0.30f && h2.normal.y > 0.9f)
                        {
                            provas.Add(new Prova { nome = $"{c.name} meio-fio {(dy > 0 ? "subindo" : "descendo")} {dy * 100:F0} cm", ini = h.point + Vector3.up * 0.05f - d * 1.2f, dir = d, dur = 3f, chaoY = Mathf.Min(h.point.y, h2.point.y) });
                            provas.Add(new Prova { nome = $"{c.name} meio-fio volta", ini = h2.point + d * 1.2f + Vector3.up * 0.05f, dir = -d, dur = 3.5f, chaoY = Mathf.Min(h.point.y, h2.point.y) });
                            meio++; break;
                        }
                    }
                if (achou < 1)
                {
                    foreach (var d in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                        provas.Add(new Prova { nome = $"{c.name} andar {d}", ini = h.point + Vector3.up * 0.05f, dir = d, dur = 3f, chaoY = h.point.y });
                    achou++;
                }
            }
        }
        rotuloS = rotulo; sb = new StringBuilder($"bairro {rotulo}: colisores _col_o12j carregados {cols.Count}, no bairro {noBairro.Count}; provas {provas.Count}\n");
        File.WriteAllText(rod, "0/" + provas.Count);
        atual = -1; fase = 2; EditorApplication.update -= Passo; EditorApplication.update += Passo;
        return $"começou: {provas.Count} provas em {bairro} ({noBairro.Count} colisores novos carregados no bairro)";
    }

    static void Passo()
    {
        string rod = DIR + "andar_rodando.txt";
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
                int ok = provas.Count(p => p.res.StartsWith("OK"));
                sb.Insert(0, $"RESULTADO {bairro}: {ok}/{provas.Count} OK\n");
                File.WriteAllText(DIR + "andar_" + rotuloS + ".txt", sb.ToString(), new UTF8Encoding(false)); try { File.Delete(rod); } catch { }
                return;
            }
            var p = provas[atual]; PipaVerse.Jogo.DirTeste = null;
            typeof(PipaVerse.Jogo).GetMethod("ConferirPor", F).Invoke(j, new object[] { p.ini });
            t0 = agora; fase = 0; File.WriteAllText(rod, (atual + 1) + "/" + provas.Count);
            return;
        }
        var pr = provas[atual]; var pos = jog.Posicao;
        if (fase == 0) { if (agora - t0 > 4.0) { PipaVerse.Jogo.DirTeste = pr.dir; t0 = agora; fase = 1; } return; }
        pr.yMin = Mathf.Min(pr.yMin, pos.y);
        if (agora - t0 < pr.dur) return;
        PipaVerse.Jogo.DirTeste = null; pr.fim = pos;
        float andou = Vector3.ProjectOnPlane(pos - pr.ini, Vector3.up).magnitude;
        bool chao = Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, out var hc, 0.7f, mask, QueryTriggerInteraction.Ignore);
        bool caiu = pr.yMin < pr.chaoY - 0.5f || !chao;
        bool parede = Physics.Raycast(pos + Vector3.up * 0.9f, pr.dir, 0.8f, mask, QueryTriggerInteraction.Ignore);
        bool preso = andou < 0.3f && !parede;
        pr.res = caiu ? "QUEDA" : preso ? "PRESO" : "OK";
        sb.AppendLine($"{pr.res}\t{pr.nome}\tandou {andou:F2} m\ty ini {pr.ini.y:F2} min {pr.yMin:F2} fim {pos.y:F2}\tchão embaixo={(chao ? hc.collider.name + " " + (pos.y - hc.point.y).ToString("F2") + " m" : "NÃO")}{(parede ? "\tparede na frente" : "")}");
        fase = 2;
    }
}

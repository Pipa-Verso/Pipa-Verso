using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Escadas de agarrar (01/10/2026): nos telhados sem escada de concreto ou de ferro, uma escada vertical de
    /// vergalhão presa na parede, que acaba RENTE à laje (laterais terminam no piso da laje, último degrau 25 cm abaixo),
    /// como na animação aprovada (subir_escada_mao / sair_escada_mao_topo). Regras medidas antes de aceitar:
    ///  * laje de piso no topo (não telha), sem mureta nem nada na área de chegada (0,9 x 0,6 m);
    ///  * parede lisa atrás da escada de baixo até o topo (nada de porta, janela, grade, toldo ou aparelho);
    ///  * 0,75 m livres na frente da parede (o corpo fica atrás dos degraus) do chão até a laje;
    ///  * chão nivelado no pé; altura acima de 2,4 m (abaixo disso o jogador já sobe escalando o muro).
    /// Degraus a cada 25 cm contados da laje para baixo; degraus a 18 cm da parede; largura 0,44 m.
    /// Saída: tools/escadas_mao_plano.json e Resources/escadas_mao.json.
    /// </summary>
    public static class EscadasMaoPlanejar
    {
        const float AFASTA = 0.18f, MEIA_LARG = 0.22f, PASSO = 0.25f, CORPO = 0.75f, ALTURA_MIN = 2.4f;
        const int CAM = 12;
        static StringBuilder DIAG = new StringBuilder();

        [MenuItem("Pipa Verse/Escadas/Planejar escadas de agarrar")]
        public static void Planejar()
        {
            var raizTools = "../tools/";
            var lista = JArray.Parse(File.ReadAllText(raizTools + "predios_lista.json"));
            // bloco com escada de concreto/ferro QUE CHEGA no telhado do grupo (02/10: a do Cuboid_831 vai a um andar
            // de baixo, e o grupo 4 ficava sem acesso ao telhado)
            var topoEscada = new Dictionary<string, List<float>>();
            foreach (var arq in new[] { "escadas_laje_plano.json", "escadas_ferro_plano.json" })
                if (File.Exists(raizTools + arq))
                    foreach (JObject e in JObject.Parse(File.ReadAllText(raizTools + arq))["escadas"])
                    {
                        var pr = (string)e["predio"];
                        if (!topoEscada.TryGetValue(pr, out var l)) topoEscada[pr] = l = new List<float>();
                        l.Add((float)e["topo"]);
                    }
            // escadas já colocadas ficam como estão (mesmo id, mesmo lugar): só os grupos novos são planejados
            var antigas = new Dictionary<int, JObject>(); int id = 4001;
            if (File.Exists(raizTools + "escadas_mao_plano.json"))
                foreach (JObject e in JObject.Parse(File.ReadAllText(raizTools + "escadas_mao_plano.json"))["escadas"])
                { antigas[(int)e["grupo"]] = e; id = Mathf.Max(id, (int)e["id"] + 1); }
            var colisao = GameObject.Find("Colisao").transform;
            var motivos = new Dictionary<string, int>();
            void M(string m) => motivos[m] = motivos.TryGetValue(m, out var v) ? v + 1 : 1;
            var escadas = new JArray(); var usadas = new List<Vector3>();
            int semEscada = 0, novas = 0;
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            foreach (JObject p in lista)
            {
                var nomes = p["nomes"].Select(x => (string)x).ToList();
                float topo = (float)p["topo"];
                if (nomes.Any(nm => topoEscada.TryGetValue(nm, out var l) && l.Any(y => Mathf.Abs(y - topo) < 0.5f))) continue;
                semEscada++;
                if (antigas.TryGetValue((int)p["id"], out var ja))
                { usadas.Add(new Vector3((float)ja["px"], 0, (float)ja["pz"])); escadas.Add(ja); continue; }
                var proprios = new HashSet<string>(nomes);
                JObject melhor = null; float melhorChao = float.MaxValue;
                foreach (var nome in nomes)
                {
                    var t = colisao.Find(nome); if (t == null) continue;
                    var b = t.GetComponent<BoxCollider>(); if (b == null) continue;
                    var s = Vector3.Scale(b.size, t.lossyScale); s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                    var c = t.TransformPoint(b.center); float topoCaixa = c.y + s.y / 2;
                    if (Mathf.Abs(topoCaixa - topo) > 0.35f) { M("bloco abaixo do telhado"); continue; }
                    Vector3 R = new Vector3(t.right.x, 0, t.right.z).normalized, Fw = new Vector3(t.forward.x, 0, t.forward.z).normalized;
                    foreach (var n in new[] { R, -R, Fw, -Fw })
                    {
                        var tg = Vector3.Cross(Vector3.up, n).normalized;
                        float meiaN = Mathf.Abs(Vector3.Dot(n, R)) > 0.5f ? s.x / 2 : s.z / 2;
                        float meiaT = Mathf.Abs(Vector3.Dot(tg, R)) > 0.5f ? s.x / 2 : s.z / 2;
                        var face = new Vector3(c.x, 0, c.z) + n * meiaN;
                        for (float a = -meiaT + 0.45f; a <= meiaT - 0.45f; a += 0.3f)
                        {
                            var pe = face + tg * a;
                            string mot = Verificar(pe, n, tg, topo, proprios, out float zt, out float chao);
                            if (mot != null) { M(mot); continue; }
                            if (chao < melhorChao - 0.01f)
                            {
                                melhorChao = chao;
                                int degraus = Mathf.FloorToInt((zt - chao - 0.12f) / PASSO);
                                melhor = new JObject
                                {
                                    ["id"] = 0, ["predio"] = nome, ["grupo"] = (int)p["id"], ["px"] = pe.x, ["pz"] = pe.z, ["nx"] = n.x, ["nz"] = n.z,
                                    ["topo"] = zt, ["chao"] = chao, ["degraus"] = degraus, ["passo"] = PASSO, ["afasta"] = AFASTA, ["meia_largura"] = MEIA_LARG,
                                    ["mureta"] = muretaAtual != null ? muretaAtual.name : "",
                                };
                                if (muretaAtual != null)
                                {
                                    var mb = muretaAtual.bounds;
                                    melhor["mureta_min"] = new JArray(mb.min.x, mb.min.y, mb.min.z); melhor["mureta_max"] = new JArray(mb.max.x, mb.max.y, mb.max.z);
                                }
                            }
                        }
                    }
                }
                if (melhor == null) continue;
                var centro = new Vector3((float)melhor["px"], 0, (float)melhor["pz"]);
                if (usadas.Any(u => (u - centro).magnitude < 1.5f)) { M("perto de outra escada"); continue; }
                melhor["id"] = id++; usadas.Add(centro); escadas.Add(melhor); novas++;
            }
            Physics.queriesHitBackfaces = costas;
            var json = new JObject { ["escadas"] = escadas }.ToString();
            File.WriteAllText(raizTools + "escadas_mao_plano.json", json);
            File.WriteAllText("Assets/PipaVerse/Resources/escadas_mao.json", json);
            AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/escadas_mao.json");
            var sb = new StringBuilder($"ESCADAS_MAO_PLANO telhados_sem_escada={semEscada} com_escada_de_agarrar={escadas.Count} novas={novas}\n");
            foreach (var kv in motivos.OrderByDescending(x => x.Value).Take(14)) sb.AppendLine($"  {kv.Value} {kv.Key}");
            Debug.Log(sb.ToString()); Debug.Log("DIAG_MAO " + DIAG); DIAG.Clear();
        }

        static Collider muretaAtual;
        /// <summary>Mureta da borda (01/10/2026, Eduardo: abrir vão nela): caixa fina (até 30 cm) e baixa (até 1,1 m) apoiada na
        /// laje, ao longo desta parede e na beira dela.</summary>
        static bool EhMureta(Collider col, Vector3 pe, Vector3 n, float zt)
        {
            if (!(col is BoxCollider) || !col.name.StartsWith("Cuboid")) return false;
            var b = col.bounds;
            if (b.min.y < zt - 0.25f || b.max.y > zt + 1.15f) return false;
            float esp = Mathf.Abs(n.x) > 0.5f ? b.size.x : b.size.z;
            if (esp > 0.32f) return false;
            float d = Vector3.Dot(b.center - pe, n);                 // a mureta fica na beira (até 35 cm para dentro)
            return d < 0.16f && d > -0.40f;                          // pode estar sobre o beiral, um pouco para fora
        }

        static bool Ignorar(Collider col, HashSet<string> proprios)
        {
            if (col.name == "Cuboid_0" || proprios.Contains(col.name)) return true;
            var r = col.transform.root.name;
            if (r == "Vasos") return true;                                   // vasos saem do caminho
            var pai = col.transform.parent;
            if (pai != null && pai.parent != null && pai.parent.name == "ChaoIrregular") return true;
            return false;
        }

        /// <summary>Confere uma escada com o pé da parede em 'pe' (no plano da face), normal 'n' para fora.</summary>
        static string Verificar(Vector3 pe, Vector3 n, Vector3 tg, float topoGrupo, HashSet<string> proprios, out float zt, out float chao)
        {
            zt = chao = 0f;
            // laje: piso logo atrás da borda, na altura do telhado do grupo, e não é telha
            var lj = pe - n * 0.45f;
            if (!Physics.Raycast(new Vector3(lj.x, topoGrupo + 2f, lj.z), Vector3.down, out var hl, 3f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return "sem laje";
            zt = hl.point.y;
            if (Mathf.Abs(zt - topoGrupo) > 0.35f) return "laje em outro nível";
            if (Physics.Raycast(new Vector3(lj.x, zt + 2f, lj.z), Vector3.down, out var hv, 2.3f, 1 << CAM, QueryTriggerInteraction.Ignore)
                && hv.point.y > zt - 0.1f && hv.collider.name.Contains("telha")) return "telhado de telha";
            // área de chegada livre (sem mureta, caixa d'água, vaso fixo...)
            var cheg = pe - n * 0.40f + Vector3.up * (zt + 0.5f);
            muretaAtual = null;
            foreach (var col in Physics.OverlapBox(cheg, new Vector3(0.45f, 0.42f, 0.32f), Quaternion.LookRotation(-n), Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
            {
                if (Ignorar(col, proprios)) continue;
                if (EhMureta(col, pe, n, zt)) { if (muretaAtual != null && muretaAtual != col) return "duas muretas na chegada"; muretaAtual = col; continue; }
                return "objeto na chegada";
            }
            // chão no pé (nivelado na frente da escada)
            float? ch0 = null;
            foreach (var off in new[] { n * 0.45f, n * 0.75f, n * 0.45f + tg * 0.3f, n * 0.45f - tg * 0.3f })
            {
                var q = pe + off;
                if (!Physics.Raycast(new Vector3(q.x, zt - 0.3f, q.z), Vector3.down, out var hg, 40f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) return "sem chão no pé";
                if (ch0 == null) ch0 = hg.point.y;
                else if (Mathf.Abs(hg.point.y - ch0.Value) > 0.12f) return "chão desnivelado no pé";
            }
            chao = ch0.Value;
            if (zt - chao < ALTURA_MIN) return "baixo (sobe escalando)";
            // volume do corpo na frente da parede, do chão até a laje
            var meio = pe + n * (CORPO * 0.5f + 0.02f) + Vector3.up * ((chao + zt) * 0.5f + 0.08f);
            var meia = new Vector3(0.40f, (zt - chao) * 0.5f - 0.1f, CORPO * 0.5f - 0.02f);
            foreach (var col in Physics.OverlapBox(meio, meia, Quaternion.LookRotation(n), Tri.MascaraCenario, QueryTriggerInteraction.Ignore))
                if (!Ignorar(col, proprios) && col != muretaAtual)
                {
                    if (muretaAtual == null && EhMureta(col, pe, n, zt)) { muretaAtual = col; continue; }   // mureta na beira (sobre o beiral)
                    // laje do próprio prédio (placa fina no nível do telhado): o beiral pode avançar até 16 cm
                    var bb = col.bounds;
                    if (Mathf.Abs(bb.max.y - zt) < 0.06f && bb.size.y < 0.4f)
                    {
                        float aval = 0f;
                        for (float k = 0f; k < 0.6f; k += 0.02f) if (bb.Contains(pe + n * k + Vector3.up * (zt - 0.05f))) aval = k;
                        if (aval > 0.16f) return "beiral largo";
                        continue;
                    }
                    if (DIAG.Length < 4000 && col.name.StartsWith("Cuboid")) { var cb = col.bounds; DIAG.AppendLine($"frente {string.Join(",", proprios)} pe={pe:F1} n={n:F0} chao={chao:F2} zt={zt:F2}: {col.name} min={cb.min:F2} max={cb.max:F2}"); }
                    return "ocupado na frente (" + (col.name.StartsWith("Cuboid") ? "prédio/muro" : col.name.Length > 14 ? col.name.Substring(0, 14) : col.name) + ")";
                }
            // parede lisa atrás e nada saliente na frente (malha visível): raios de fora para a parede
            for (float y = chao + 0.25f; y < zt - 0.28f; y += 0.3f)          // acima disso é o beiral da laje (já conferido)
                foreach (float lat in new[] { -MEIA_LARG, 0f, MEIA_LARG })
                {
                    var o = pe + n * 0.85f + tg * lat; o.y = y;
                    if (!Physics.Raycast(o, -n, out var hw, 1.2f, 1 << CAM, QueryTriggerInteraction.Ignore)) return "sem parede atrás";
                    if (hw.distance < 0.85f - 0.08f) return "objeto saliente na fachada";
                    if (hw.distance > 0.85f + 0.12f) return "recuo (porta/janela)";
                    var nm = hw.collider.name;
                    if (nm.Contains("madeira") || nm.Contains("vidro") || nm.Contains("metal") || nm.Contains("liso")) return "porta/janela/grade atrás";
                }
            return null;
        }
    }
}

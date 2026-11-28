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
    /// Escadas externas de ferro até a laje (30/09/2026, item 5 do Eduardo, foto de referência: escada de
    /// emergência em zigue-zague encostada na parede). Duas faixas paralelas à parede: a de dentro sobe num sentido,
    /// a de fora no outro; patamar de fundo inteiro (duas faixas) em cada ponta, a cada meio andar. Cada lance tem
    /// 8 degraus de 25 cm; o espelho sai da altura real até a laje. Aqui só se planeja (tools/escadas_ferro_plano.json);
    /// o Blender modela (tools/escadas_ferro_blender.py) e EscadasFerro.Colocar põe na cena com colisão degrau a degrau.
    /// </summary>
    public static class EscadasFerro
    {
        static int diag; static StringBuilder diagSb = new StringBuilder();
        static Dictionary<string, string> gruposAtuais; static string grupoAtual;
        const float FAIXA = 0.90f, PISO = EscadasLaje.PISO_PADRAO, ESP = EscadasLaje.ESP_PADRAO, PATAMAR = 0.9f, FOLGA = 0.25f;
        const int DEGRAUS = 8;
        const int CAM = 12;
        static float Comprimento => PATAMAR * 2 + DEGRAUS * PISO;       // 3,8 m ao longo da parede

        static bool Abertura(string n) => n.Contains("madeira") || n.Contains("vidro");

        [MenuItem("Pipa Verse/Escadas/Planejar escadas de ferro (prédios altos)")]
        public static void Planejar()
        {
            var sb = new StringBuilder();
            var motivos = new Dictionary<string, int>();
            void M(string m) => motivos[m] = motivos.TryGetValue(m, out var v) ? v + 1 : 1;
            var escadas = new JArray();
            var usadas = new List<Vector3>();
            var existentes = GameObject.Find("EscadasLaje");
            var comLaje = new HashSet<string>();
            var planoLaje = "../tools/escadas_laje_plano.json";
            var grupos = TelhadosPredios.Grupos(); var telhadoComEscada = new HashSet<string>();
            if (File.Exists(planoLaje)) foreach (JObject e in JObject.Parse(File.ReadAllText(planoLaje))["escadas"])
                comLaje.Add(grupos.TryGetValue((string)e["predio"], out var gl) ? gl : (string)e["predio"]);
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            int total = 0, id = 3001;
            foreach (Transform t in GameObject.Find("Colisao").transform)
            {
                var b = t.GetComponent<BoxCollider>(); if (b == null || !b.enabled) continue;
                var s = Vector3.Scale(b.size, t.lossyScale);
                // prédio alto (subida até a laje de 6 m ou mais, 01/10/2026): escada de ferro; abaixo disso é a de concreto
                if (s.y < 2.5f || Mathf.Min(s.x, s.z) < 2.5f || Mathf.Max(s.x, s.z) > 40f) continue;
                if (grupos.TryGetValue(t.name, out var grupo) && (telhadoComEscada.Contains(grupo) || comLaje.Contains(grupo))) { M("telhado já tem escada"); continue; }
                grupoAtual = grupos.TryGetValue(t.name, out var gAt) ? gAt : t.name; gruposAtuais = grupos;
                total++;
                var c = t.TransformPoint(b.center);
                float baseP = c.y - s.y / 2, topoParede = c.y + s.y / 2;
                // laje (não telhado de telha) e a altura do piso dela
                if (!Physics.Raycast(new Vector3(c.x, topoParede + 4f, c.z), Vector3.down, out var hTopo, 6f, ~0, QueryTriggerInteraction.Ignore)) { M("sem topo"); continue; }
                if (hTopo.collider.name.Contains("telha")) { M("telhado de telha"); continue; }
                float laje = hTopo.point.y;
                if (laje < topoParede - 0.05f || laje > topoParede + 0.5f) { M("laje em outro nível"); continue; }
                JObject melhor = null; float melhorNota = float.MaxValue;
                foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                foreach (float sentido in new[] { 1f, -1f })
                {
                    var tg = Vector3.Cross(Vector3.up, n) * sentido;     // a escada sobe para um lado ou para o outro
                    float meiaN = Mathf.Abs(n.x) > 0 ? s.x / 2 : s.z / 2, meiaT = Mathf.Abs(tg.x) > 0.5f ? s.x / 2 : s.z / 2;
                    if (meiaT * 2 < Comprimento + 0.3f) { M("parede curta"); continue; }
                    var parede = new Vector3(c.x, 0, c.z) + n * meiaN;
                    for (float t0 = -meiaT + 0.15f; t0 <= meiaT - Comprimento - 0.15f; t0 += 0.4f)
                    {
                        var ini = parede + tg * t0;              // canto da escada na parede (ponta de baixo)
                        float baseEsc = baseP;
                        string motivo = Verificar(b, ini, n, tg, ref baseEsc, laje, out float nota);
                        if (motivo != null) { M(motivo); continue; }
                        if (nota < melhorNota)
                        {
                            melhorNota = nota;
                            melhor = Montar(id, t.name, ini, n, tg, baseEsc, laje);
                        }
                    }
                }
                if (melhor == null) continue;
                var centro = new Vector3((float)melhor["cx"], 0, (float)melhor["cz"]);
                if (usadas.Any(u => (u - centro).magnitude < 2f)) { M("perto de outra escada"); continue; }
                usadas.Add(centro); escadas.Add(melhor); id++;
                if (grupos.TryGetValue(t.name, out var gr)) telhadoComEscada.Add(gr);
            }
            Physics.queriesHitBackfaces = costas;
            // prédio sem lugar para o zigue-zague: a de ferro contornando o prédio (planejada em EscadasLaje)
            int contorno = 0;
            var arqC = "../tools/escadas_ferro_contorno.json";
            if (File.Exists(arqC))
                foreach (JObject e in JObject.Parse(File.ReadAllText(arqC))["escadas"])
                {
                    var g = grupos.TryGetValue((string)e["predio"], out var gg) ? gg : (string)e["predio"];
                    if (telhadoComEscada.Contains(g) || comLaje.Contains(g)) continue;
                    var centro = new Vector3((float)e["cx"], 0, (float)e["cz"]);
                    if (usadas.Any(u => (u - centro).magnitude < 2f)) { M("perto de outra escada"); continue; }
                    e["id"] = id++; usadas.Add(centro); escadas.Add(e); telhadoComEscada.Add(g); contorno++;
                }
            sb.AppendLine($"ferro contornando o prédio: {contorno}");
            File.WriteAllText("../tools/escadas_ferro_plano.json", new JObject { ["escadas"] = escadas }.ToString());
            sb.AppendLine($"ESCADAS_FERRO_PLANO predios_altos={total} com_escada={escadas.Count}");
            foreach (var kv in motivos.OrderByDescending(x => x.Value)) sb.AppendLine($"  {kv.Value} {kv.Key}");
            sb.Append(diagSb); diagSb.Clear(); diag = 0;
            Debug.Log(sb.ToString());
        }

        public static string[] DiagNomes = { "Cuboid_876", "Cuboid_549", "Cuboid_772" };
        [MenuItem("Pipa Verse/Escadas/Diagnosticar escadas de ferro (3 prédios)")]
        public static void Diagnosticar()
        {
            var sb = new StringBuilder(); sb.AppendLine("DIAG_FERRO");
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            foreach (var nome in DiagNomes)
            {
                var t = GameObject.Find("Colisao/" + nome).transform; var b = t.GetComponent<BoxCollider>();
                var s = Vector3.Scale(b.size, t.lossyScale); var c = t.TransformPoint(b.center);
                float baseP = c.y - s.y / 2, topo = c.y + s.y / 2;
                Physics.Raycast(new Vector3(c.x, topo + 4f, c.z), Vector3.down, out var hT, 6f, ~0, QueryTriggerInteraction.Ignore);
                float laje = hT.point.y;
                sb.AppendLine($"{nome} {s:F1} base {baseP:F2} topo {topo:F2} laje {laje:F2} ({hT.collider?.name})");
                foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    var tg = Vector3.Cross(Vector3.up, n);
                    float meiaN = Mathf.Abs(n.x) > 0 ? s.x / 2 : s.z / 2, meiaT = Mathf.Abs(tg.x) > 0.5f ? s.x / 2 : s.z / 2;
                    var parede = new Vector3(c.x, 0, c.z) + n * meiaN;
                    { var o = parede + n * 2f; o.y = baseP + s.y * 0.5f; string r = "";
                      foreach (float dy in new[] { -2f, 0f, 2f }) { var oo = o + Vector3.up * dy; r += Physics.Raycast(oo, -n, out var hw, 4f, 1 << CAM, QueryTriggerInteraction.Ignore) ? $" {2f - hw.distance:F2}({hw.collider.name.Substring(4, 10)})" : " -"; }
                      sb.AppendLine($"  face {n}: parede visível a{r} m da caixa"); }
                    var cont = new Dictionary<string, int>();
                    for (float t0 = -meiaT + 0.15f; t0 <= meiaT - Comprimento - 0.15f; t0 += 0.4f)
                    {
                        float be = baseP; var m = Verificar(b, parede + tg * t0, n, tg, ref be, laje, out _) ?? "OK";
                        if (m == "pé da escada desnivelado" || m == "laje baixa demais") m += $" (chão {be:F2})";
                        cont[m] = cont.TryGetValue(m, out var v) ? v + 1 : 1;
                    }
                    sb.AppendLine($"  face {n}: " + string.Join("; ", cont.Select(kv => $"{kv.Value}× {kv.Key}")));
                }
            }
            Physics.queriesHitBackfaces = costas;
            sb.Append(diagSb); diagSb.Clear(); diag = 0;
            Debug.Log(sb.ToString());
        }

        /// <summary>Confere a escada inteira; devolve o motivo de recusa ou null. Nota menor = melhor (menos janelas atrás).</summary>
        static string Verificar(BoxCollider predio, Vector3 ini, Vector3 n, Vector3 tg, ref float baseP, float laje, out float nota)
        {
            nota = 0f;
            // base = chão de verdade no pé da escada (a caixa do prédio fica enterrada no morro)
            var pe0 = ini + tg * (PATAMAR * 0.5f) + n * (FOLGA + FAIXA * 0.5f);
            if (!Physics.Raycast(new Vector3(pe0.x, laje - 0.5f, pe0.z), Vector3.down, out var hp, laje - baseP + 3f, ~(1 << CAM), QueryTriggerInteraction.Ignore)) return "sem chão no pé";
            baseP = hp.point.y;
            if (laje - baseP < 6f) return "abaixo de 6 m: escada de concreto";
            float fundo = FOLGA + FAIXA * 2;
            var rot = Quaternion.LookRotation(tg, Vector3.up);
            var centro = ini + tg * (Comprimento / 2) + n * (FOLGA + FAIXA);
            // escada de ferro: presa na parede e em colunas. Só o pé (chegada + primeiro patamar, faixa de dentro) pede chão
            // nivelado; embaixo do resto o chão pode descer (coluna mais comprida), mas não pode subir para dentro da escada
            for (float a = -1.0f; a <= Comprimento; a += 0.3f)
                for (float w = FOLGA + 0.1f; w <= fundo - 0.05f; w += 0.35f)
                {
                    bool pe = a < PATAMAR + 0.3f && w <= FOLGA + FAIXA;
                    if (a < 0 && !pe) continue;
                    var p = ini + tg * a + n * w;
                    bool tem = Physics.Raycast(new Vector3(p.x, baseP + 1.0f, p.z), Vector3.down, out var h, 8f, ~(1 << CAM), QueryTriggerInteraction.Ignore);
                    if (pe && a < PATAMAR) { if (!tem) return "sem chão no pé"; if (Mathf.Abs(h.point.y - baseP) > 0.2f) return "pé da escada desnivelado"; }
                    else if (tem)
                    {
                        // o chão fica abaixo do degrau que passa por cima (1º lance na faixa de dentro), ou 1,2 m abaixo do resto
                        float teto = (w <= FOLGA + FAIXA && a >= PATAMAR && a < PATAMAR + DEGRAUS * PISO) ? baseP + ((a - PATAMAR) / PISO) * ESP - 0.03f : baseP + 1.2f;
                        if (h.point.y > teto) return "chão sobe sob a escada";
                    }
                }
            // nada no volume da escada (prédios vizinhos, postes, muros, árvores): só o chão e vasos
            var meia = new Vector3(Comprimento / 2 + 0.05f, (laje + 1.1f - baseP - 0.1f) / 2, fundo / 2 - 0.03f);
            var cc = centro; cc.y = baseP + 0.1f + meia.y;
            foreach (var col in Physics.OverlapBox(cc, meia, rot, ~0, QueryTriggerInteraction.Ignore))
            {
                if (col == teste || EscadasLaje.EscadaVelha(col)) continue;
                if (col == predio || col.transform.root.name == "Vasos") continue;
                if (gruposAtuais != null && col.transform.parent != null && col.transform.parent.name == "Colisao"
                    && gruposAtuais.TryGetValue(col.name, out var gc) && gc == grupoAtual) continue;   // outro bloco do mesmo telhado
                var doPredio = predio.bounds; doPredio.Expand(new Vector3(0.6f, 2.5f, 0.6f));
                if (doPredio.Contains(col.bounds.min) && doPredio.Contains(col.bounds.max)) continue;   // laje, mureta e rufo do próprio prédio
                if (col.gameObject.layer == CAM) continue;
                if (col.bounds.max.y <= baseP + 0.06f) continue;               // o chão
                var p = col.transform.parent;
                if (p != null && p.parent != null && p.parent.name == "ChaoIrregular") continue;
                { if (col.name.StartsWith("Cuboid") && diag < 25) { diag++; diagSb.AppendLine($"DIAGF {predio.name} face {n} t0 ini={ini:F1}: {col.name} {col.bounds.size:F1} em {col.bounds.center:F1}"); } return "ocupado por " + (col.name.StartsWith("Cuboid") ? "prédio/muro" : col.name.Length > 14 ? col.name.Substring(0, 14) : col.name); }
            }
            // malha visível: toldo, sacada, ar-condicionado, caixa de luz no caminho (a 12 cm ou mais da parede)
            var meiaV = new Vector3(Comprimento / 2, meia.y, fundo / 2 - 0.08f);
            var meiaV2 = meiaV; meiaV2.y = (laje + 1.1f - baseP - 0.3f) / 2; meiaV = meiaV2;
            var cv = centro + n * 0.06f; cv.y = baseP + 0.3f + meiaV.y;
            foreach (var col in Physics.OverlapBox(cv, meiaV, rot, 1 << CAM, QueryTriggerInteraction.Ignore))
            {
                var nm = col.name;
                if (EscadasLaje.EscadaVelha(col)) continue;
                if (nm.Contains("reboco") || nm.Contains("tijolo") || nm.Contains("textura") || nm.Contains("pedra") || nm.Contains("concreto"))
                {
                    // parede de outro volume entrando na escada
                    var bt = Teste(cv, meiaV, rot);
                    if (Physics.ComputePenetration(bt, cv, rot, col, col.transform.position, col.transform.rotation, out var dp, out float d) && d > 0.03f && Vector3.Dot(dp, n) < 0.7f) return $"parede no caminho ({(nm.Length > 20 ? nm.Substring(4, 16) : nm)} dir {dp.x:F0},{dp.y:F0},{dp.z:F0})";
                    continue;
                }
                return "objeto na fachada (" + (nm.Contains("metal") ? "metal/toldo" : nm.Contains("madeira") ? "madeira" : nm.Contains("liso") ? "aparelho" : "outro") + ")";
            }
            // porta atrás da escada no térreo: a escada não tapa porta
            for (float a = 0.1f; a < Comprimento; a += 0.2f)
                for (float y = baseP + 0.3f; y < baseP + 2.1f; y += 0.3f)
                {
                    var o = ini + tg * a + n * 0.4f; o.y = y;
                    if (Physics.Raycast(o, -n, out var h, 0.6f, 1 << CAM, QueryTriggerInteraction.Ignore) && h.collider.name.Contains("madeira")) return "porta atrás";
                }
            // janelas atrás (pior nota) — a referência passa na frente das janelas, mas melhor evitar
            for (float a = 0.1f; a < Comprimento; a += 0.3f)
                for (float y = baseP + 0.5f; y < laje; y += 0.4f)
                {
                    var o = ini + tg * a + n * 0.4f; o.y = y;
                    if (Physics.Raycast(o, -n, out var h, 0.6f, 1 << CAM, QueryTriggerInteraction.Ignore) && Abertura(h.collider.name)) nota += 1f;
                }
            // chegada na laje: piso livre logo atrás da mureta
            var lj = ini + tg * (Comprimento - PATAMAR / 2) - n * 0.6f;
            if (!Physics.Raycast(new Vector3(lj.x, laje + 2f, lj.z), Vector3.down, out var hl, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hl.point.y - laje) > 0.25f) return "laje sem piso livre na chegada";
            return null;
        }

        static BoxCollider teste;
        static BoxCollider Teste(Vector3 c, Vector3 meia, Quaternion r)
        {
            if (teste == null) { var g = new GameObject("teste_escada_ferro") { hideFlags = HideFlags.HideAndDontSave }; teste = g.AddComponent<BoxCollider>(); }
            teste.transform.SetPositionAndRotation(c, r); teste.size = meia * 2; return teste;
        }

        /// <summary>Lances e patamares. Faixa de dentro sobe no sentido tg, a de fora volta; patamares nas pontas.</summary>
        static JObject Montar(int id, string predio, Vector3 ini, Vector3 n, Vector3 tg, float baseP, float laje)
        {
            float altura = laje - baseP;
            // degrau da 1461 (espelho fixo); o primeiro lance fica mais curto e a sobra da altura é um degrau de entrada
            int nTot = Mathf.FloorToInt((altura + 0.001f) / ESP); float esp = ESP, sobra = altura - nTot * ESP;
            int lances = Mathf.Max(2, Mathf.CeilToInt(nTot / (float)DEGRAUS));
            int primeiro = nTot - DEGRAUS * (lances - 1);
            var segs = new JArray();
            float y = baseP;
            JObject Seg(bool lance, Vector3 a, Vector3 d, float comp, float larg, int degraus) => new JObject
            {
                ["lance"] = lance, ["ax"] = a.x, ["ay"] = a.y, ["az"] = a.z, ["dx"] = d.x, ["dz"] = d.z,
                ["fx"] = n.x, ["fz"] = n.z, ["degraus"] = degraus, ["espelho"] = lance ? esp : 0f, ["comp"] = comp, ["largura"] = larg,
            };
            for (int k = 0; k < lances; k++)
            {
                bool ida = k % 2 == 0;                                        // ida: faixa de dentro, sentido +tg
                var faixa = n * (FOLGA + FAIXA * (ida ? 0.5f : 1.5f));
                var d = ida ? tg : -tg;
                int nd = k == 0 ? primeiro : DEGRAUS;
                var a = ini + faixa + tg * (ida ? PATAMAR + (DEGRAUS - nd) * PISO : PATAMAR + DEGRAUS * PISO); a.y = y;
                if (k == 0 && sobra > 0.015f)
                {
                    var pe = a - tg * (2f * PISO); pe.y = y + sobra;
                    segs.Add(Seg(false, pe, tg, 2f * PISO, FAIXA, 0));
                    y += sobra; a.y = y;
                }
                segs.Add(Seg(true, a, d, nd * PISO, FAIXA, nd));
                y += nd * esp;
                // patamar na ponta de chegada, as duas faixas (a = meio do fundo, d = ao longo da parede)
                var pa = ini + n * (FOLGA + FAIXA) + tg * (ida ? PATAMAR + DEGRAUS * PISO : 0f); pa.y = y;
                segs.Add(Seg(false, pa, tg, PATAMAR, FAIXA * 2, 0));
            }
            var centro = ini + tg * (Comprimento / 2) + n * (FOLGA + FAIXA);
            return new JObject
            {
                ["id"] = id, ["predio"] = predio, ["base"] = baseP, ["topo"] = laje, ["lances"] = lances, ["espelho"] = esp,
                ["piso"] = PISO, ["faixa"] = FAIXA, ["cx"] = centro.x, ["cz"] = centro.z,
                ["nx"] = n.x, ["nz"] = n.z, ["tx"] = tg.x, ["tz"] = tg.z, ["ix"] = ini.x, ["iz"] = ini.z, ["segmentos"] = segs,
            };
        }
    }
}

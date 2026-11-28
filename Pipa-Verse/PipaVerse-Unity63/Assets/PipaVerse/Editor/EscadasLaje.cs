using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Planeja as escadas externas de acesso às lajes (substitui as do Codex, que ficavam na frente de portas,
    /// soltas no ar e em zigue-zague). Como numa favela real, a escada é de alvenaria MACIÇA, encostada nas
    /// paredes do próprio prédio, e contorna a casa: lance numa face, patamar na quina, lance na face seguinte...
    /// até a laje. Regras medidas antes de aceitar:
    ///  * nenhuma porta, janela, veneziana, grade, toldo ou caixa de luz na parede atrás/abaixo da escada até a
    ///    linha dos degraus + 2,1 m (raios na malha visual; madeira/vidro/metal/liso e recuo de vão);
    ///  * volume da escada + 2,1 m de cabeça livre de qualquer colisão ou malha visual (vizinhos, vasos, toldos...);
    ///  * pé da escada com 1,2 m livre e nivelado; nenhuma porta de frente para a escada a menos de 1,6 m;
    ///  * chega ao lado da laje andável, sem mureta alta;
    ///  * espelho ≤ 20 cm, piso 25 cm, largura 0,90 m, patamar de topo 0,9 m.
    /// Saída: tools/escadas_laje_plano.json (o Blender modela; o Unity importa e põe colisão).
    /// </summary>
    public static class EscadasLaje
    {
        // degrau padrão = escadaria 1461 (01/10/2026): piso 27 cm, espelho 18,75 cm — as animações aprovadas servem em todas
        public const float PISO_PADRAO = 0.27f, ESP_PADRAO = 0.1875f;
        const float LARG = 0.90f, PISO = PISO_PADRAO, CABECA = 2.1f, F = 0.02f, PATAMAR = 0.9f;
        const int CAM = 12;

        public class Seg
        {
            public bool lance; public Vector3 a;            // a = início no eixo da faixa, na altura do piso de partida
            public Vector3 dir, fora; public int degraus; public float espelho, comp, limParede = 999f;   // comp: comprimento ao longo de dir; limParede: até onde há parede atrás
        }
        class Plano { public string predio; public List<Seg> segs = new List<Seg>(); public float baseY, topoY, pont; public bool ferro; }

        static bool Parede(string n) => n.Contains("reboco") || n.Contains("tijolo") || n.Contains("pedra") || n.Contains("concreto") || n.Contains("textura");
        static bool Abertura(string n) => n.Contains("madeira") || n.Contains("vidro") || n.Contains("metal") || n.Contains("liso");
        static Dictionary<string, int> motivos;
        static void Motivo(string m) { motivos[m] = motivos.TryGetValue(m, out var v) ? v + 1 : 1; if (porPredio != null) porPredio.Add(m); }
        static Collider lajeAtual; static float topoParedeAtual;
        /// <summary>Altura do contato: parte de cima da caixa testada (o beiral visual da laje só encosta lá em cima).</summary>
        static float TopoVolume(Collider col, Vector3 centro, Vector3 meia, Quaternion rot) => col.bounds.min.y;
        static HashSet<string> porPredio; static StringBuilder depura; static bool DET;
        static Dictionary<string, string> grupos; static string grupoAtual;
        public static string Diagnosticar(string nome)
        {
            DET = true; motivos = new Dictionary<string, int>(); porPredio = null;
            var t = GameObject.Find("Colisao/" + nome).transform; var b = t.GetComponent<BoxCollider>();
            var s = Vector3.Scale(b.size, t.lossyScale); var c = t.TransformPoint(b.center); c.y = 0;
            float topo = t.TransformPoint(b.center).y + s.y * 0.5f; float tp = topo; lajeAtual = null; topoParedeAtual = topo;
            foreach (var h in Physics.RaycastAll(new Vector3(c.x, tp + 3f, c.z), Vector3.down, 3.2f, ~(1 << CAM), QueryTriggerInteraction.Ignore))
                if (h.collider != b && h.point.y >= tp - 0.01f && h.point.y < tp + 0.6f && h.point.y > topo) { topo = h.point.y; lajeAtual = h.collider; }
            Vector3 R = new Vector3(t.right.x, 0, t.right.z).normalized, Fw = new Vector3(t.forward.x, 0, t.forward.z).normalized;
            float Meia(Vector3 d) => Mathf.Abs(Vector3.Dot(d, R)) > 0.5f ? s.x * 0.5f : s.z * 0.5f;
            var sb = new StringBuilder($"{nome} tam={s:F2} topo={topo:F2} centro={c:F2} | ");
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            foreach (var fo in new[] { R, -R, Fw, -Fw })
                foreach (float sentido in new[] { 1f, -1f })
                {
                    var dir = Vector3.Cross(Vector3.up, fo).normalized * sentido; float meiaDir = Meia(dir);
                    for (float a0 = -meiaDir + 0.1f; a0 < meiaDir - 0.5f; a0 += 0.6f)
                    {
                        motivos.Clear(); var p = Montar(c, fo, dir, a0, topo, Meia, b);
                        sb.AppendLine($"fo={fo:F0} dir={dir:F0} a0={a0:F1}: " + (p != null ? "OK" : string.Join(";", motivos.Keys)));
                    }
                }
            Physics.queriesHitBackfaces = costas; DET = false;
            return sb.ToString();
        }

        [MenuItem("Pipa Verse/Escadas/Planejar escadas das lajes")]
        public static void Planejar()
        {
            motivos = new Dictionary<string, int>(); depura = new StringBuilder();
            var planos = new List<Plano>();
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            int total = 0;
            grupos = TelhadosPredios.Grupos(); var telhadoComEscada = new HashSet<string>();
            foreach (Transform t in GameObject.Find("Colisao").transform)
            {
                var b = t.GetComponent<BoxCollider>(); if (b == null) continue;
                var s = Vector3.Scale(b.size, t.lossyScale);
                // prédio baixo (subida até a laje menor que 6 m, 01/10/2026): escada de concreto; de 6 m para cima é a de ferro
                if (s.y < 2.5f || Mathf.Min(s.x, s.z) < 2.5f || Mathf.Max(s.x, s.z) > 40f) continue;
                grupoAtual = grupos.TryGetValue(t.name, out var gAt) ? gAt : t.name;
                if (grupos.TryGetValue(t.name, out var grupo) && telhadoComEscada.Contains(grupo)) { Motivo("telhado já tem escada"); continue; }
                total++;
                var c = t.TransformPoint(b.center); c.y = 0;
                float topoParede = t.TransformPoint(b.center).y + s.y * 0.5f;
                float topo = topoParede; topoParedeAtual = topoParede;
                lajeAtual = null;
                foreach (var h in Physics.RaycastAll(new Vector3(c.x, topoParede + 3f, c.z), Vector3.down, 3.2f, ~(1 << CAM), QueryTriggerInteraction.Ignore))
                    if (h.collider != b && h.point.y >= topoParede - 0.01f && h.point.y < topoParede + 0.6f && h.point.y > topo) { topo = h.point.y; lajeAtual = h.collider; }
                // só laje: telhado de telha não é laje
                if (Physics.Raycast(new Vector3(c.x, topo + 5f, c.z), Vector3.down, out var hTopo, 8f, 1 << CAM, QueryTriggerInteraction.Ignore) && hTopo.collider.name.Contains("telha"))
                { Motivo("telhado de telha (não é laje)"); continue; }
                Vector3 R = new Vector3(t.right.x, 0, t.right.z).normalized, Fw = new Vector3(t.forward.x, 0, t.forward.z).normalized;
                float Meia(Vector3 d) => Mathf.Abs(Vector3.Dot(d, R)) > 0.5f ? s.x * 0.5f : s.z * 0.5f;
                Plano melhor = null;
                porPredio = new HashSet<string>();
                foreach (var fo in new[] { R, -R, Fw, -Fw })
                    foreach (float sentido in new[] { 1f, -1f })
                    {
                        var dir = Vector3.Cross(Vector3.up, fo).normalized * sentido;
                        float meiaDir = Meia(dir);
                        for (float a0 = -meiaDir + 0.1f; a0 < meiaDir - 0.5f; a0 += 0.3f)
                        {
                            var p = Montar(c, fo, dir, a0, topo, Meia, b);
                            if (p == null) continue;
                            if (melhor == null || p.pont < melhor.pont) melhor = p;
                        }
                    }
                if (melhor != null) { planos.Add(melhor); if (grupos.TryGetValue(t.name, out var gr)) telhadoComEscada.Add(gr); }
                else if (s.y < 3.2f && depura.Length < 6000) depura.AppendLine(t.name + ": " + string.Join(" / ", porPredio));
            }
            Debug.Log("DEPURA_ESCADAS " + depura);
            Physics.queriesHitBackfaces = costas;
            // escadas de prédios diferentes não podem ficar coladas
            var final = new List<Plano>();
            foreach (var p in planos)
            {
                bool perto = false;
                // o percurso inteiro (amostrado a cada 25 cm), não só o meio dos lances: pés de escada em cima de outra
                foreach (var q in final) foreach (var sp in p.segs) foreach (var sq in q.segs)
                    for (float u = 0f; u <= sp.comp && !perto; u += 0.25f)
                        for (float v = 0f; v <= sq.comp && !perto; v += 0.25f)
                        {
                            var x = sp.a + sp.dir * u; var y = sq.a + sq.dir * v;
                            if (new Vector2(x.x - y.x, x.z - y.z).magnitude < LARG + 0.6f && Mathf.Abs(x.y - y.y) < CABECA + 0.4f) perto = true;
                        }
                if (!perto) final.Add(p);
            }
            Gravar(final.FindAll(x => !x.ferro));
            GravarFerro(final.FindAll(x => x.ferro));
            var log = new StringBuilder($"ESCADAS_PLANO predios={total} com_escada={final.Count} (candidatas {planos.Count})\n");
            var lista = new List<KeyValuePair<string, int>>(motivos); lista.Sort((x, y) => y.Value.CompareTo(x.Value));
            foreach (var kv in lista) log.AppendLine($"  {kv.Value} {kv.Key}");
            Debug.Log(log.ToString());
        }

        static Vector3 Meio(Seg s) => s.a + s.dir * (s.comp * 0.5f);

        /// <summary>Monta a escada começando na face 'fo', em 'a0' ao longo de 'dir', contornando as quinas até a laje.</summary>
        static Plano Montar(Vector3 c, Vector3 fo, Vector3 dir, float a0, float topo, System.Func<Vector3, float> Meia, BoxCollider predio)
        {
            var p0 = c + fo * (Meia(fo) + F + LARG * 0.5f) + dir * a0;
            // chão de quem chega: o mais baixo da área do pé (meio-fio ou calçada não pode virar o 1º degrau alto demais)
            float chao = float.NaN;
            for (float u = 0.15f; u <= 1.2f; u += 0.15f)
            {
                float ch = Chao(p0 - dir * u, topo);
                if (!float.IsNaN(ch) && (float.IsNaN(chao) || ch < chao)) chao = ch;
            }
            if (float.IsNaN(chao)) { Motivo("sem chão"); return null; }
            float subida = topo - chao;
            if (subida < 1.2f) { Motivo("altura fora"); return null; }
            // espelho fixo da 1461; o que sobra da altura (menos de um espelho) vira um degrau de entrada no pé
            int n = Mathf.FloorToInt((subida + 0.001f) / ESP_PADRAO); float esp = ESP_PADRAO;
            float sobra = subida - n * esp;
            // 6 m ou mais (01/10/2026): o mesmo traçado contornando o prédio, mas de ferro (vazada, presa na parede)
            var plano = new Plano { baseY = chao, topoY = topo, ferro = subida >= 6f };
            int feitos = 0; float y = chao; float a = a0; int faces = 0;
            if (sobra > 0.015f)
            {
                var pe = p0; pe.y = chao + sobra;
                plano.segs.Add(new Seg { lance = false, a = pe, dir = dir, fora = fo, comp = 2f * PISO, limParede = Meia(dir) - 0.03f - a0 });
                y = chao + sobra; a = a0 + 2f * PISO;
            }
            while (true)
            {
                faces++;
                if (faces > 4) { Motivo("precisaria de mais de 4 faces"); return null; }
                float fimFace = Meia(dir) + F;
                var inicio = c + fo * (Meia(fo) + F + LARG * 0.5f) + dir * a; inicio.y = y;
                int cabem = Mathf.FloorToInt((fimFace - a) / PISO);
                int restantes = n - feitos;
                if (cabem >= restantes && (fimFace - a) - restantes * PISO >= PATAMAR - 0.001f)
                {
                    plano.segs.Add(new Seg { lance = true, a = inicio, dir = dir, fora = fo, degraus = restantes, espelho = esp, comp = restantes * PISO, limParede = Meia(dir) - 0.03f - a });
                    var pt = inicio + dir * (restantes * PISO); pt.y = topo;
                    plano.segs.Add(new Seg { lance = false, a = pt, dir = dir, fora = fo, comp = PATAMAR });
                    break;
                }
                int k = Mathf.Min(cabem, restantes);
                if (k < 3) { Motivo("face curta demais"); return null; }
                if (k == restantes) k = restantes - 1;
                plano.segs.Add(new Seg { lance = true, a = inicio, dir = dir, fora = fo, degraus = k, espelho = esp, comp = k * PISO, limParede = Meia(dir) - 0.03f - a });
                feitos += k; y += k * esp;
                var pq = inicio + dir * (k * PISO); pq.y = y;
                float compQ = (fimFace + LARG) - (a + k * PISO);
                plano.segs.Add(new Seg { lance = false, a = pq, dir = dir, fora = fo, comp = compQ });
                var novoFo = dir; var novoDir = -fo;
                a = -(Meia(fo) + F);
                fo = novoFo; dir = novoDir;
            }
            string m = Verificar(plano, predio);
            if (m != null) { Motivo(m); return null; }
            float cobre = 0; foreach (var sg in plano.segs) cobre += sg.comp;
            plano.pont = cobre + plano.segs.Count * 0.5f;
            plano.predio = predio.transform.name;
            return plano;
        }

        static float Chao(Vector3 p, float teto)
        {
            var hits = Physics.RaycastAll(new Vector3(p.x, teto - 0.3f, p.z), Vector3.down, 30f, ~(1 << CAM), QueryTriggerInteraction.Ignore);
            float melhor = float.NaN;
            foreach (var h in hits) if (float.IsNaN(melhor) || h.point.y > melhor) melhor = h.point.y;
            return melhor;
        }

        /// <summary>Chão logo abaixo do nível de partida (ignora o que está acima dele: telhados, beirais).</summary>
        static float ChaoSob(Vector3 p, float nivel)
        {
            float melhor = float.NaN;
            foreach (var h in Physics.RaycastAll(new Vector3(p.x, nivel + 0.3f, p.z), Vector3.down, 30f, ~(1 << CAM), QueryTriggerInteraction.Ignore))
                if (h.point.y <= nivel + 0.1f && (float.IsNaN(melhor) || h.point.y > melhor)) melhor = h.point.y;
            return melhor;
        }

        /// <summary>Escadas antigas na cena (serão trocadas pelas novas na importação): não ocupam lugar.</summary>
        public static bool EscadaVelha(Collider col)
        {
            var r = col.transform.root.name;
            return r == "EscadasLaje" || r == "EscadasFerro" || col.name.StartsWith("cam_escada");
        }

        static bool Ignoravel(Collider col, BoxCollider predio)
        {
            if (col == predio || col == teste || col == lajeAtual) return true;      // a laje do próprio prédio (beiral de 15 cm rente à parede)
            var pai = col.transform.parent;
            if (pai != null && pai.parent != null && pai.parent.name == "ChaoIrregular") return true;
            if (col.name == "Cuboid_0") return true;
            if (EscadaVelha(col)) return true;
            // outro bloco do mesmo telhado (o prédio é feito de várias caixas)
            if (grupos != null && grupoAtual != null && col.transform.parent != null && col.transform.parent.name == "Colisao"
                && grupos.TryGetValue(col.name, out var gc) && gc == grupoAtual) return true;
            if (col.transform.root.name == "Vasos") return true;          // vasos são móveis: saem do caminho da escada
            return false;
        }

        static string Verificar(Plano p, BoxCollider predio)
        {
            foreach (var sg in p.segs)
            {
                var rot = Quaternion.LookRotation(sg.dir, Vector3.up);
                int partes = sg.lance ? sg.degraus : 1;
                for (int i = 0; i < partes; i++)
                {
                    float s0 = sg.lance ? i * PISO : 0f, s1 = sg.lance ? s0 + PISO : sg.comp;
                    float topoParte = sg.lance ? sg.a.y + (i + 1) * sg.espelho : sg.a.y;
                    var centro = sg.a + sg.dir * ((s0 + s1) * 0.5f);
                    float y0 = p.baseY + 0.04f, y1 = topoParte + CABECA;
                    centro.y = (y0 + y1) * 0.5f;
                    var meia = new Vector3(LARG * 0.5f - 0.01f, (y1 - y0) * 0.5f, (s1 - s0) * 0.5f - 0.005f);
                    foreach (var col in Physics.OverlapBox(centro, meia, rot, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (Ignoravel(col, predio)) continue;
                        if (col.gameObject.layer == CAM && Parede(col.name))
                        {
                            var bt = BoxTeste(centro, meia, rot);
                            // a parede de trás (faixa de pedra, beiral da laje, mureta) pode encostar até 15 cm, só empurrando para fora;
                            // parede de lado (vizinho, quina) não
                            if (Physics.ComputePenetration(bt, centro, rot, col, col.transform.position, col.transform.rotation, out var dirPen, out float dd)
                                && dd > 0.012f && !(Vector3.Dot(dirPen, sg.fora) > 0.7f && dd < 0.15f)
                                && !(dirPen.y < -0.7f && dd < 0.25f && y1 - dd >= topoParedeAtual - 0.35f))   // beiral da própria laje sobre a cabeça, na chegada
                                return DET ? $"encosta em {col.name} dd={dd:F3} dir={dirPen:F2} fora={sg.fora:F2} parte={i}/{partes} y={centro.y:F2} lance={sg.lance}" : "encosta em parede de outro volume";
                            continue;
                        }
                        if (col.gameObject.layer == CAM)
                        {
                            var bt2 = BoxTeste(centro, meia, rot);
                            if (!Physics.ComputePenetration(bt2, centro, rot, col, col.transform.position, col.transform.rotation, out var dp2, out float d2)
                                || d2 <= 0.012f || (Vector3.Dot(dp2, sg.fora) > 0.7f && d2 < 0.15f)) continue;
                        }
                        var n = col.name; int k = n.IndexOf("tri_");
                        if (DET) return $"ocupado por {n} parte={i}/{partes} centro={centro:F2} lance={sg.lance}";
                        return "ocupado por " + (k >= 0 ? n.Substring(k, Mathf.Min(18, n.Length - k)) : (n.StartsWith("Cuboid") ? "prédio vizinho" : n.StartsWith("vaso") ? "vaso" : n));
                    }
                }
                for (float s = 0.05f; s < Mathf.Min(sg.comp - 0.02f, sg.limParede); s += 0.2f)
                {
                    float linha = (sg.lance ? sg.a.y + Mathf.Min(sg.degraus, s / PISO + 1) * sg.espelho : sg.a.y) + CABECA;
                    var baseParede = sg.a + sg.dir * s - sg.fora * (LARG * 0.5f + F);
                    for (float y = p.baseY + 0.15f; y < Mathf.Min(linha, p.topoY - 0.1f); y += 0.25f)
                    {
                        var o = baseParede + sg.fora * 0.25f; o.y = y;
                        if (!Physics.Raycast(o, -sg.fora, out var h, 0.6f, 1 << CAM, QueryTriggerInteraction.Ignore))
                        {
                            if (!sg.lance) continue;
                            return "sem parede atrás do lance";
                        }
                        float degrauAqui = sg.lance ? sg.a.y + Mathf.Min(sg.degraus, s / PISO + 1) * sg.espelho : sg.a.y;
                        bool tapa = p.ferro ? (y < p.baseY + 2.1f && degrauAqui < p.baseY + 2.3f) : y < degrauAqui;
                        if (!tapa) continue;
                        if (h.distance > 0.25f + F + 0.06f) return "recuo de porta/janela";
                        var nm = h.collider.name;
                        if (p.ferro ? nm.Contains("madeira") : Abertura(nm)) return "porta/janela/grade na parede";
                    }
                }
                for (float s = 0f; s < sg.comp; s += 0.3f)
                    for (float y = sg.a.y + 0.5f; y < sg.a.y + 2.0f; y += 0.5f)
                    {
                        var o = sg.a + sg.dir * s + sg.fora * (LARG * 0.5f); o.y = y;
                        if (sg.a.y < p.baseY + 0.5f && Physics.Raycast(o, sg.fora, out var h, 1.2f, 1 << CAM, QueryTriggerInteraction.Ignore) && h.collider.name.Contains("madeira")) return "porta de frente";
                    }
            }
            // a escada inteira apoia em chão nivelado (nada de degrau ou patamar sobre um desnível: não flutua)
            foreach (var sg in p.segs)
                for (float s = 0.05f; s < sg.comp; s += 0.2f)
                    for (float w = -LARG * 0.5f + 0.05f; w <= LARG * 0.5f - 0.05f; w += 0.2f)
                    {
                        var q = sg.a + sg.dir * s + sg.fora * w;
                        float ch = ChaoSob(q, p.baseY);
                        if (float.IsNaN(ch) || Mathf.Abs(ch - p.baseY) > 0.08f) return "chão desnivelado sob a escada";
                    }
            var s0g = p.segs[0];
            for (float s = -1.2f; s <= -0.15f; s += 0.25f)
            {
                var q = s0g.a + s0g.dir * s;
                float ch = Chao(q, p.topoY);
                if (float.IsNaN(ch) || Mathf.Abs(ch - p.baseY) > 0.12f) return "pé da escada sem chão nivelado";
                var cc = q; cc.y = p.baseY + 1.1f;
                foreach (var col in Physics.OverlapBox(cc, new Vector3(LARG * 0.5f - 0.05f, 0.95f, 0.1f), Quaternion.LookRotation(s0g.dir), ~0, QueryTriggerInteraction.Ignore))
                    if (!Ignoravel(col, predio) && !(col.gameObject.layer == CAM && Parede(col.name))) return "pé da escada obstruído";
            }
            var top = p.segs[p.segs.Count - 1];
            var lj = top.a + top.dir * (top.comp * 0.5f) - top.fora * (LARG * 0.5f + F + 0.45f);
            if (!Physics.Raycast(new Vector3(lj.x, p.topoY + 3f, lj.z), Vector3.down, out var hl, 4f, ~0, QueryTriggerInteraction.Ignore)) return "sem laje";
            if (hl.point.y > p.topoY + 0.25f) return "mureta/obstáculo na laje";
            if (hl.point.y < p.topoY - 0.3f) return "laje em outro nível";
            return null;
        }

        static void Gravar(List<Plano> planos)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture; var sb = new StringBuilder("{\"escadas\":[\n");
            for (int i = 0; i < planos.Count; i++)
            {
                var p = planos[i];
                sb.Append(string.Format(ci, "{{\"id\":{0},\"predio\":\"{1}\",\"base\":{2:F4},\"topo\":{3:F4},\"largura\":{4},\"piso\":{5},\"segmentos\":[", 2001 + i, p.predio, p.baseY, p.topoY, LARG, PISO));
                for (int j = 0; j < p.segs.Count; j++)
                {
                    var s = p.segs[j];
                    sb.Append(string.Format(ci, "{{\"lance\":{0},\"ax\":{1:F4},\"ay\":{2:F4},\"az\":{3:F4},\"dx\":{4:F4},\"dz\":{5:F4},\"fx\":{6:F4},\"fz\":{7:F4},\"degraus\":{8},\"espelho\":{9:F5},\"comp\":{10:F4} }}{11}",
                        s.lance ? "true" : "false", s.a.x, s.a.y, s.a.z, s.dir.x, s.dir.z, s.fora.x, s.fora.z, s.degraus, s.espelho, s.comp, j + 1 < p.segs.Count ? "," : ""));
                }
                sb.Append("]}").Append(i + 1 < planos.Count ? ",\n" : "\n");
            }
            sb.Append("]}");
            File.WriteAllText("../tools/escadas_laje_plano.json", sb.ToString());
        }

        /// <summary>As de 6 m ou mais contornando o prédio vão para o plano de ferro (EscadasFerro junta às de zigue-zague).</summary>
        static void GravarFerro(List<Plano> planos)
        {
            var arr = new Newtonsoft.Json.Linq.JArray();
            foreach (var p in planos)
            {
                var segs = new Newtonsoft.Json.Linq.JArray(); int lances = 0; float esp = 0f;
                foreach (var sg in p.segs)
                {
                    if (sg.lance) { lances++; esp = sg.espelho; }
                    segs.Add(new Newtonsoft.Json.Linq.JObject
                    {
                        ["lance"] = sg.lance, ["ax"] = sg.a.x, ["ay"] = sg.a.y, ["az"] = sg.a.z, ["dx"] = sg.dir.x, ["dz"] = sg.dir.z,
                        ["fx"] = sg.fora.x, ["fz"] = sg.fora.z, ["degraus"] = sg.degraus, ["espelho"] = sg.lance ? sg.espelho : 0f, ["comp"] = sg.comp, ["largura"] = LARG,
                    });
                }
                var s0 = p.segs[0]; var cc = Meio(s0);
                var ini = s0.a - s0.fora * (LARG * 0.5f + F);
                arr.Add(new Newtonsoft.Json.Linq.JObject
                {
                    ["id"] = 0, ["predio"] = p.predio, ["base"] = p.baseY, ["topo"] = p.topoY, ["lances"] = lances, ["espelho"] = esp,
                    ["piso"] = PISO, ["faixa"] = LARG, ["cx"] = cc.x, ["cz"] = cc.z, ["nx"] = s0.fora.x, ["nz"] = s0.fora.z,
                    ["tx"] = s0.dir.x, ["tz"] = s0.dir.z, ["ix"] = ini.x, ["iz"] = ini.z, ["contorno"] = true, ["segmentos"] = segs,
                });
            }
            File.WriteAllText("../tools/escadas_ferro_contorno.json", new Newtonsoft.Json.Linq.JObject { ["escadas"] = arr }.ToString());
        }

        static BoxCollider teste;
        static BoxCollider BoxTeste(Vector3 centro, Vector3 meia, Quaternion rot)
        {
            if (teste == null) { var go = new GameObject("__teste_escada") { hideFlags = HideFlags.HideAndDontSave }; teste = go.AddComponent<BoxCollider>(); }
            teste.transform.SetPositionAndRotation(centro, rot); teste.size = meia * 2f; teste.center = Vector3.zero;
            Physics.SyncTransforms();
            return teste;
        }
    }
}

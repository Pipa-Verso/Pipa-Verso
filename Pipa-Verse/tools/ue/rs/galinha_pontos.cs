// Escolhe 3 "terreiros" por bairro (2 galinhas cada) e grava Resources/Animais/galinhas_pontos.json. Não mexe na cena.
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
    const int MASK = ~(1 << 8 | 1 << 9 | 1 << 10 | 1 << 11 | 1 << 13);
    static bool Chao(Vector3 xz, out RaycastHit h) => Physics.Raycast(new Vector3(xz.x, 60, xz.z), Vector3.down, out h, 80f, MASK, QueryTriggerInteraction.Ignore);
    static string Base(string n) => Regex.Replace(n, @"[_\.]?\d+$", "");
    public static string Run() {
        var sb = new StringBuilder(); var json = new StringBuilder("{\"terreiros\":[");
        var regioes = new[]{
            ("Vila", -78f, 78f, -95f, 60f, new[]{"terra_obj", "grama_obj", "Chao_grama_cidade"}),
            ("LajeNova", -110f, 110f, 190f, 395f, new[]{"Chao_Nivel_Baixo", "Patamar_Medio", "Patamar_Alto"})};
        bool primeiro = true;
        var EVITAR = new List<Vector3>();
        foreach (var mi in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Where(m => m.GetType().Name == "MoradorInfo")) {
            EVITAR.Add(mi.transform.position);
            var rota = mi.GetType().GetField("rota")?.GetValue(mi) as System.Collections.IEnumerable; if (rota != null) foreach (var o in rota) if (o is Vector3 v) EVITAR.Add(v);
        }
        // amarelinha é criada só no Play (medida em Play: chão 31..34 x 26..27); 10 m de folga = 2 pontos a 8 m de raio
        EVITAR.Add(new Vector3(32.5f, 3f, 26.5f)); EVITAR.Add(new Vector3(34.5f, 3f, 26.5f)); EVITAR.Add(new Vector3(30.5f, 3f, 26.5f));
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("amarelinha"))) EVITAR.Add(r.bounds.center);
        sb.AppendLine("pontos a evitar (moradores, rotas, amarelinha): " + EVITAR.Count);
        foreach (var (nome, x0, x1, z0, z1, bons) in regioes) {
            var cands = new List<(Vector3 p, int livres, string chao)>();
            for (float x = x0 + 4; x <= x1 - 4; x += 2) for (float z = z0 + 4; z <= z1 - 4; z += 2) {
                if (!Chao(new Vector3(x, 0, z), out var h) || h.normal.y < 0.98f) continue;
                string b = Base(h.collider.name); if (!bons.Any(s => b.StartsWith(s))) continue;
                // longe de asfalto/calçada/rua (4 m)
                bool perto = false;
                for (int a = 0; a < 12 && !perto; a++) { var d = Quaternion.Euler(0, a * 30, 0) * Vector3.forward; for (float r = 1; r <= 4; r += 1.5f) if (Chao(h.point + d * r, out var h2)) { var n2 = Base(h2.collider.name).ToLower(); if (n2.Contains("asfalto") || n2.Contains("calcada") || n2.StartsWith("rua")) { perto = true; break; } } }
                if (perto) continue;
                // aberto e plano: rumos com 5 m livres a 0,25 m do chão e chão na mesma altura (±0,25)
                int livres = 0;
                for (int a = 0; a < 16; a++) {
                    var d = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward; var o = h.point + Vector3.up * 0.25f;
                    if (Physics.SphereCast(o, 0.15f, d, out _, 5f, MASK, QueryTriggerInteraction.Ignore)) continue;
                    bool plano = true; for (float r = 1; r <= 5; r += 1) if (!Chao(h.point + d * r, out var h3) || Mathf.Abs(h3.point.y - h.point.y) > 0.25f) { plano = false; break; }
                    if (plano) livres++;
                }
                // longe de gente parada/andando (moradores) e da amarelinha: 8 m
                if (EVITAR.Any(e => Vector3.Distance(new Vector3(e.x, 0, e.z), new Vector3(h.point.x, 0, h.point.z)) < 8f)) continue;
                if (livres >= 11) cands.Add((h.point, livres + (b.StartsWith("terra") ? 4 : b.StartsWith("grama_obj") ? 2 : b.StartsWith("Chao_grama") ? -3 : 0), b));
            }
            // 3 terreiros espalhados: o melhor primeiro, depois sempre o mais longe dos escolhidos (entre os bons)
            var esc = new List<(Vector3 p, int livres, string chao)>();
            int top = cands.Max(c => c.livres); var bons2 = cands.Where(c => c.livres >= top - 3).ToList();
            if (nome == "LajeNova") {   // um terreiro por nível, o mais aberto e mais perto do meio do bairro
                foreach (var nv in new[]{"Chao_Nivel_Baixo", "Patamar_Medio", "Patamar_Alto"}) {
                    var c = cands.Where(k => k.chao.StartsWith(nv)).OrderByDescending(k => k.livres).ThenBy(k => Vector3.Distance(k.p, new Vector3(0, k.p.y, 290))).FirstOrDefault();
                    if (c.chao != null) esc.Add(c);
                }
            } else esc.Add(bons2.OrderByDescending(c => c.livres).First());
            while (esc.Count < 3) esc.Add(bons2.OrderByDescending(c => esc.Min(e => Vector3.Distance(e.p, c.p))).First());
            sb.AppendLine($"== {nome}: {cands.Count} candidatos");
            foreach (var e in esc) {
                sb.AppendLine($"   terreiro {e.p.ToString("F1")} chão={e.chao} rumos livres={e.livres}/16");
                json.Append(primeiro ? "" : ",").Append($"{{\"bairro\":\"{nome}\",\"x\":{e.p.x.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"y\":{e.p.y.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"z\":{e.p.z.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"galinhas\":2}}"); primeiro = false;
            }
        }
        json.Append("]}");
        var cam = "Assets/PipaVerse/Resources/Animais/galinhas_pontos.json"; System.IO.File.WriteAllText(cam, json.ToString()); UnityEditor.AssetDatabase.ImportAsset(cam);
        return sb.ToString();
    }
}

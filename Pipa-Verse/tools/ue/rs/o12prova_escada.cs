// 13/11/2026 (o12a, prova combinada): o jogador SOBE uma escada de degraus perto dele. Acha colisores com "escada"/"degrau"
// no nome (sem as de agarrar), 0,6–6 m de desnível ao longo do lado maior, a até RAIO m; põe o jogador 1,2 m antes do pé da escada
// e anda (Jogo.DirTeste) 7 s para o alto. OK = subiu ≥ 70% do desnível sem cair. Resultado em o12a/prova_escada.txt.
using System.IO; using System.Linq; using System.Text; using UnityEditor; using UnityEngine;
public static class Script
{
    const float RAIO = 80f; const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/prova_escada.txt";
    static string Caminho(Transform t) { var s = new StringBuilder(t.name); for (var p = t.parent; p != null; p = p.parent) s.Insert(0, p.name + "/"); return s.ToString(); }
    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
        var p0 = jog.Posicao; int mask = PipaVerse.Tri.MascaraCenario;
        foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .Where(c => !c.isTrigger && (c.bounds.center - p0).magnitude < RAIO)
                     .OrderBy(c => (c.bounds.center - p0).sqrMagnitude))
        {
            var n = (c.name + "|" + (c.transform.parent ? c.transform.parent.name : "")).ToLowerInvariant();
            if (!(n.Contains("escada") || n.Contains("degrau") || n.Contains("stair")) || n.Contains("mao") || n.Contains("agarrar") || n.Contains("ferro") || n.Contains("lateral")) continue;
            var b = c.bounds; bool emX = b.size.x >= b.size.z; var eixo = emX ? Vector3.right : Vector3.forward; float meio = (emX ? b.size.x : b.size.z) * 0.5f - 0.3f;
            float Alt(Vector3 q) => c.Raycast(new Ray(new Vector3(q.x, b.max.y + 1f, q.z), Vector3.down), out var h, b.size.y + 2f) ? h.point.y : float.NaN;
            float ya = Alt(b.center - eixo * meio), yb = Alt(b.center + eixo * meio);
            if (float.IsNaN(ya) || float.IsNaN(yb) || Mathf.Abs(yb - ya) < 0.6f || Mathf.Abs(yb - ya) > 6f) continue;
            var dir = yb > ya ? eixo : -eixo; var pe = b.center - dir * (meio + 0.3f + 1.2f);
            if (!Physics.Raycast(new Vector3(pe.x, Mathf.Min(ya, yb) + 1.5f, pe.z), Vector3.down, out var hc, 3f, mask, QueryTriggerInteraction.Ignore)) continue;
            if (Physics.CheckCapsule(hc.point + Vector3.up * 0.4f, hc.point + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
            float desnivel = Mathf.Abs(yb - ya), yIni = hc.point.y;
            jog.Teleportar(hc.point + Vector3.up * 0.05f);
            File.WriteAllText(SAIDA, $"andando: {Caminho(c.transform)} desnível {desnivel:F2} m, início y={yIni:F2}\n");
            double t0 = EditorApplication.timeSinceStartup; float yMin = yIni, yMax = yIni; bool andando = false;
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= cb; PipaVerse.Jogo.DirTeste = null; return; }
                double dt = EditorApplication.timeSinceStartup - t0; var y = jog.Posicao.y; yMin = Mathf.Min(yMin, y); yMax = Mathf.Max(yMax, y);
                if (!andando && dt > 0.8) { PipaVerse.Jogo.DirTeste = dir; andando = true; }
                if (dt < 7.8) return;
                PipaVerse.Jogo.DirTeste = null; EditorApplication.update -= cb;
                float subiu = yMax - yIni; bool ok = subiu >= desnivel * 0.7f && yMin > yIni - 1f;
                File.AppendAllText(SAIDA, $"{(ok ? "OK" : "FALHA")}: subiu {subiu:F2} de {desnivel:F2} m (y {yIni:F2} → máx {yMax:F2}, final {y:F2}, mín {yMin:F2}) chão={jog.grounded} pos final {jog.Posicao}\n");
            };
            EditorApplication.update += cb;
            return $"subindo {Caminho(c.transform)} ({desnivel:F2} m)";
        }
        File.WriteAllText(SAIDA, "nenhuma escada de degraus a até " + RAIO + " m\n");
        return "nenhuma escada perto";
    }
}

// 13/11/2026 (o12a, prova combinada, item O12G): o jogador ENCOSTA num prédio e não atravessa. ARG = parte do nome do objeto do prédio.
// Junta os colisores sólidos dele, tenta os 4 lados: começa 2 m fora da face (chão firme, cápsula livre), anda 3 s para o centro.
// OK = parou fora da caixa do prédio (≤ 0,6 m para dentro da face, que tem saliências) e não saiu do outro lado. Imprime o centro
// do prédio (para a foto). Resultado em o12a/prova_predio.txt (acrescenta).
using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class Script
{
    const string ARG = "@ARG@"; const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12a/prova_predio.txt";
    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var jog = PipaVerse.Jogador.Atual; if (jog == null) return "sem jogador";
        var raiz = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(t => t.name.Contains(ARG) && t.GetComponentsInChildren<Collider>().Any(c => !c.isTrigger)).OrderBy(t => t.GetComponentsInChildren<Transform>().Length * -1).FirstOrDefault();
        if (raiz == null) return "não achei " + ARG + " (setor carregado?)";
        var cols = raiz.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled).ToArray();
        var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
        int mask = PipaVerse.Tri.MascaraCenario;
        foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
        {
            var face = b.center + Vector3.Scale(d, b.extents); var ini = face + d * 2f;
            if (!Physics.Raycast(new Vector3(ini.x, b.min.y + 3f, ini.z), Vector3.down, out var h, 6f, mask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.8f) continue;
            if (cols.Contains(h.collider)) continue;
            if (Physics.CheckCapsule(h.point + Vector3.up * 0.4f, h.point + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
            var dir = -d; jog.Teleportar(h.point + Vector3.up * 0.05f);
            double t0 = EditorApplication.timeSinceStartup; bool andando = false; var inicio = h.point;
            EditorApplication.CallbackFunction cb = null;
            cb = () =>
            {
                if (!Application.isPlaying) { EditorApplication.update -= cb; PipaVerse.Jogo.DirTeste = null; return; }
                double dt = EditorApplication.timeSinceStartup - t0;
                if (!andando && dt > 0.8) { PipaVerse.Jogo.DirTeste = dir; andando = true; }
                if (dt < 3.8) return;
                PipaVerse.Jogo.DirTeste = null; EditorApplication.update -= cb;
                var p = jog.Posicao; float dentro = Vector3.Dot(p - face, dir);   // > 0 = passou da face para dentro
                bool ok = dentro <= 0.6f;
                File.AppendAllText(SAIDA, $"{ARG}: {(ok ? "OK" : "FALHA")} lado {d}: andou {Vector3.Dot(p - inicio, dir):F2} m, parou a {(-dentro):F2} m da face (negativo = para dentro), y {inicio.y:F2}→{p.y:F2}; centro do prédio {b.center}, tamanho {b.size}\n");
            };
            EditorApplication.update += cb;
            return $"{ARG}: andando contra o lado {d}; centro {b.center} tamanho {b.size}";
        }
        File.AppendAllText(SAIDA, $"{ARG}: nenhum lado com chão livre; centro {b.center} tamanho {b.size}\n");
        return $"{ARG}: sem lado livre; centro {b.center} tamanho {b.size}";
    }
}

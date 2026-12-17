// o12c (12/11/2026): medição dos carros no Play, SEM carregar nada (só conta o que já está na memória).
// Memória total; Mesh/Texture2D carregados (GetRuntimeMemorySizeLong somado); prefabs de carro na memória; estacionados; trânsito.
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Profiling;

public static class Script
{
    static string MB(long b) => (b / 1048576.0).ToString("F0") + " MB";
    public static string Run()
    {
        if (!Application.isPlaying) return "fora do Play";
        var sb = new StringBuilder();
        var j = PipaVerse.Jogador.Atual;
        var o = j != null ? j.transform.position : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        sb.AppendLine($"jogador {o:F0}  t={Time.realtimeSinceStartup:F0}s");
        sb.AppendLine($"MEM alocada {MB(Profiler.GetTotalAllocatedMemoryLong())} reservada {MB(Profiler.GetTotalReservedMemoryLong())} mono {MB(Profiler.GetMonoUsedSizeLong())} gfx {MB(Profiler.GetAllocatedMemoryForGraphicsDriver())}");
        long sm = 0, st = 0; int nm = 0, nt = 0;
        foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) { sm += Profiler.GetRuntimeMemorySizeLong(m); nm++; }
        foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>()) { st += Profiler.GetRuntimeMemorySizeLong(t); nt++; }
        sb.AppendLine($"MALHAS {nm} = {MB(sm)}   TEXTURAS2D {nt} = {MB(st)}   soma {MB(sm + st)}");
        // prefabs (assets) de carro que estão na memória
        var estac = new HashSet<string> { "caminhao_bau", "caminhao_gas", "chevette", "compacto67", "furgao92", "fusca", "hatch95", "kia", "onibus", "perua68", "picape89", "sedan86", "sedan94" };
        var naMem = new List<string>();
        foreach (var g in Resources.FindObjectsOfTypeAll<GameObject>())
            if (g.transform.parent == null && !g.scene.IsValid() && estac.Contains(g.name)) naMem.Add(g.name);
        sb.AppendLine($"prefabs de estacionado na memória: {naMem.Count} [{string.Join(",", naMem.OrderBy(x => x))}]");
        // estacionados
        var pov = GameObject.Find("PovoamentoCidade");
        int lug = 0, lugOn = 0, comMalha = 0, perto = 0;
        if (pov != null)
            foreach (Transform c in pov.transform)
            {
                if (!c.name.StartsWith("carro_")) continue;
                lug++; if (c.gameObject.activeInHierarchy) lugOn++;
                if (c.GetComponentInChildren<Renderer>(true) != null) comMalha++;
                if ((c.position - o).sqrMagnitude < 150f * 150f) perto++;
            }
        sb.AppendLine($"ESTACIONADOS PovoamentoCidade: {lug} carro_ ({lugOn} ligados, {comMalha} com malha, {perto} a <150 m)");
        sb.AppendLine($"  EstacionadosPerto: lugares {PipaVerse.EstacionadosPerto.Lugares} postos {PipaVerse.EstacionadosPerto.Postos} modelos {PipaVerse.EstacionadosPerto.ModelosCarregados} cargas {PipaVerse.EstacionadosPerto.Cargas} solturas {PipaVerse.EstacionadosPerto.Solturas} limpezas {PipaVerse.EstacionadosPerto.Limpezas} vagasAchadas {PipaVerse.EstacionadosPerto.VagasAchadas} semVaga {PipaVerse.EstacionadosPerto.SemVaga} sobDemanda={PipaVerse.PovoarCidade.CarrosSobDemanda}");
        if (pov != null)
            foreach (Transform c in pov.transform)
                if (c.name.StartsWith("carro_")) sb.AppendLine($"   {c.name} {c.position:F0} d={(c.position - o).magnitude:F0} on={c.gameObject.activeInHierarchy} malha={c.GetComponentInChildren<Renderer>(true) != null} col={c.GetComponentInChildren<Collider>(true) != null} precisaVaga={(c.GetComponent<PipaVerse.CarroEstacionado>()?.precisaVaga ?? false)}");
        var mc = GameObject.Find("ModelosCenario");
        if (mc != null) { int n = 0, on = 0; foreach (Transform c in mc.transform) if (c.name.StartsWith("carro_")) { n++; if (c.gameObject.activeInHierarchy) on++; } sb.AppendLine($"ModelosCenario: {n} carro_ ({on} ligados)"); }
        // trânsito
        var tr = PipaVerse.TrafegoCidade.Instancia;
        if (tr != null)
        {
            int tot = 0, ativos = 0, acord = 0, d120 = 0, comAvatar = 0, avLonge = 0, rodasLonge = 0;
            var mods = new HashSet<string>();
            foreach (var m in tr.Motoristas)
            {
                if (m == null) continue; tot++;
                var nome = m.name; int a = nome.IndexOf('_'), b = nome.LastIndexOf('_'); if (a >= 0 && b > a) mods.Add(nome.Substring(a + 1, b - a - 1));
                if (!m.gameObject.activeInHierarchy) continue; ativos++;
                float d = (m.pos - o).magnitude;
                if (d < 130f) acord++;
                if (d < 120f) d120++;
                var mv = m.GetComponent<PipaVerse.MotoristaVeiculo>();
                if (mv != null && mv.TemAvatar) { comAvatar++; if (d > PipaVerse.PoolMotoristas.RaioSolta + 10f) avLonge++; }
                var vr = m.GetComponent<PipaVerse.VeiculoRodas>(); if (vr != null && vr.enabled && d > 120f) rodasLonge++;
            }
            sb.AppendLine($"TRANSITO Quantidade={tr.Quantidade} alvoPerto={tr.alvoPerto}: {tot} carros, {ativos} ligados, {acord} acordados (<130 m), {d120} a <120 m (rodas girando), {ativos - acord} dormindo");
            sb.AppendLine($"  motoristas com avatar {comAvatar} (pool {PipaVerse.PoolMotoristas.Tamanho}), avatar a >150 m: {avLonge}; rodas a >120 m (código pula o giro): {rodasLonge}; modelos distintos {mods.Count}");
            sb.AppendLine($"  MaquinaFraca={PipaVerse.Demo.MenuInicial.MaquinaFraca} Minimo={PipaVerse.Mundo.OrcamentoVideo.Minimo} atropelamentos={PipaVerse.Motorista.AtropelamentosPasso}");
        }
        else sb.AppendLine("TRANSITO: sem TrafegoCidade");
        return sb.ToString();
    }
}

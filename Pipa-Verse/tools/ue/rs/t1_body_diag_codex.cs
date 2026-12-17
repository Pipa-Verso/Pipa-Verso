using System.Reflection;
using UnityEngine;

public static class Script
{
    public static string Run()
    {
        var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
        if (j == null) return "Jogo ausente";
        const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var p = typeof(PipaVerse.Jogo).GetField("pipa", f)?.GetValue(j) as PipaVerse.Pipa;
        if (p == null) return "pipa ausente";
        var t = typeof(PipaVerse.Pipa);
        var pes = (Vector3?)t.GetField("jogadorPes", f)?.GetValue(p);
        var mao = (Vector3?)t.GetField("jogadorMao", f)?.GetValue(p);
        var voo = t.GetField("voo", f)?.GetValue(p);
        var folga = t.GetField("linhaComFolgaAtiva", f)?.GetValue(p);
        var lr = p.Linha;
        if (lr == null || !lr.enabled) return $"state={p.state}; voo={voo != null}; pes={pes}; mao={mao}; folga={folga}; line=off";
        var pts = new Vector3[lr.positionCount]; lr.GetPositions(pts);
        var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var pe = jog.Posicao; var cab = pe + Vector3.up * 1.75f;
        float minPoint = 999f, minSeg = 999f, arcMin = 0f, arc = 0f; int ix = -1, segIx = -1;
        for (int i = 0; i < pts.Length; i++)
        {
            arc += i == 0 ? 0f : Vector3.Distance(pts[i - 1], pts[i]);
            if (i > 0)
            {
                PipaVerse.ObstaculosPipa.PontosMaisPerto(pe,cab,pts[i],pts[i],out var x,out var y,out _);
                var d=Vector3.Distance(x,y); if (arc>=1f&&d<minPoint){minPoint=d;ix=i;arcMin=arc;}
                PipaVerse.ObstaculosPipa.PontosMaisPerto(pe,cab,pts[i-1],pts[i],out x,out y,out _);
                d=Vector3.Distance(x,y); if (arc>=1f&&d<minSeg){minSeg=d;segIx=i-1;}
            }
        }
        return $"state={p.state}; voo={voo!=null}; pes={pes}; mao={mao}; folga={folga}; n={pts.Length}; minPoint={minPoint:F2}@{ix}, arc={arcMin:F2}; minSegment={minSeg:F2}@{segIx}; handDistance={Vector3.Distance(pts[ix],mao.GetValueOrDefault()):F2}; pathLength={arc:F2}";
    }
}

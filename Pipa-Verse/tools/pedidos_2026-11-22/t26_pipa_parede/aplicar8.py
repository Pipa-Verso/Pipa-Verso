# T26 (23/11, correção CQ 2): (1) CaudaFisica.MedirLarguras: BakeMesh(false) devolve o vértice SEM a escala do transform; multiplicar
# por localToWorldMatrix aplicava a escala 2,138 de novo (medido em t26_bake.cs: vértice a 5,35 m do osso de maior peso; com TRS sem
# escala, 0,08–0,32 m) -> a largura/espessura/eixo da fita saíam errados. (2) Linha da pipa caída: o trecho que cruza algo põe o ponto
# no ponto de entrada (pela normal), e não mais na coluna de chão embaixo dele (que podia estar dentro da escada/portão).
import sys, io
S = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/"
def editar(arq, pares):
    p = S + arq
    s = io.open(p, encoding="utf-8", newline="").read()
    NL = "\r\n" if "\r\n" in s else "\n"; s = s.replace("\r\n", "\n")
    for a, b in pares:
        n = s.count(a)
        if n != 1: print("FALHOU", arq, n, repr(a[:90])); sys.exit(1)
        s = s.replace(a, b)
    if NL == "\r\n": s = s.replace("\n", "\r\n")
    io.open(p, "w", encoding="utf-8", newline="").write(s); print("ok", arq)

editar("CaudaFisica.cs", [(
"                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = smr.transform.localToWorldMatrix;",
"                    // BakeMesh(false) devolve o vértice sem a escala do transform: só posição e rotação (com localToWorldMatrix a escala\n"
"                    // entrava duas vezes e a fita media metros de largura)\n"
"                    smr.BakeMesh(tmp, false); tmp.GetVertices(vs); var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);")])

editar("PipaParede.cs", [(
"""                var q = h.point + h.normal * 0.02f;
                if (Physics.Raycast(linePts[i] + Vector3.up * 1.5f, Vector3.down, out var hc, 1.6f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && hc.distance > 0f)
                    q = new Vector3(linePts[i].x, Mathf.Max(hc.point.y + 0.01f, linePts[i].y), linePts[i].z);
                if (!Physics.Linecast(linePts[i - 1], q, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) linePts[i] = q;
                else linePts[i] = new Vector3(linePts[i].x, Mathf.Max(linePts[i].y, h.point.y + 0.02f), linePts[i].z);""",
"""                // o trecho cruza algo (escada, portão, mureta, carro): o ponto sobe por cima do que está naquela coluna (raio de 12 m
                // acima para baixo) — a linha passa por cima, como passaria de verdade
                var cx = linePts[i];
                if (Physics.Raycast(new Vector3(cx.x, Mathf.Max(cx.y, h.point.y) + 12f, cx.z), Vector3.down, out var ht, 14f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && ht.point.y + 0.02f > cx.y)
                    linePts[i] = new Vector3(cx.x, ht.point.y + 0.02f, cx.z);
            }
            // 2ª volta: o trecho até a pipa e os que ainda cortam quina na diagonal
            for (int i = n - 2; i >= 1; i--)
            {
                bool cruza = Physics.Linecast(linePts[i], linePts[i + 1], Tri.MascaraCenario, QueryTriggerInteraction.Ignore) || Physics.Linecast(linePts[i - 1], linePts[i], Tri.MascaraCenario, QueryTriggerInteraction.Ignore);
                if (!cruza) continue;
                var cx = linePts[i];
                if (Physics.Raycast(new Vector3(cx.x, cx.y + 12f, cx.z), Vector3.down, out var ht, 14f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) && ht.point.y + 0.02f > cx.y)
                    linePts[i] = new Vector3(cx.x, ht.point.y + 0.02f, cx.z);""")])

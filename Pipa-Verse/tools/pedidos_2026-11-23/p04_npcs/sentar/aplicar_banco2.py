# 26/11/2026 (P04 SENTAR, banco, 2a parte): sobre o AssentoNpc.cs que ja tem a altura pela malha (aplicar_banco.py / commit 7eda5345e).
# Medido no despejo q3 do sentare1 (sentar/onde_entra.py): 913 vertices = encosto 349 (braco 157, quadril 85, tronco 66, antebraco 41, 2-6 cm atras
# do osso do quadril) + tampo 564 (mao 475 entre -46 e +20 mm do tampo; canela 89 na borda). A lista de colisores do "banco" incluia Lixeira_013.
#   1) lixeira (e qualquer objeto que nao seja banco) fora da lista de colisores do banco;
#   2) depois da altura, o corpo (sem as maos) e testado contra o banco inteiro: com vertice dentro, vai 2 cm para a frente por passo (ate 25 cm);
#   3) mao abaixo do tampo sobe pelo braco o que foi medido (PesNoChaoNpc.maoSobe, ate 10 cm);
#   so congela com duas medidas iguais e 0 vertice.
# Uso: python -I aplicar_banco2.py <Mundo/AssentoNpc.cs>
import io, sys

f = sys.argv[1]
s = io.open(f, encoding="utf-8", newline="").read()
crlf = "\r\n" in s
s = s.replace("\r\n", "\n")


def rep(a, b):
    global s
    if b in s:
        return
    assert s.count(a) == 1, (a[:80], s.count(a))
    s = s.replace(a, b)


rep("                if (c.GetComponentInParent<Morador>() != null || c.GetComponentInParent<Jogador>() != null) continue;\n",
    "                if (c.GetComponentInParent<Morador>() != null || c.GetComponentInParent<Jogador>() != null) continue;\n"
    "                if (!EhBanco(c.transform)) continue;   // 26/11/2026 (P04 SENTAR): a lixeira ao lado entrava como \"banco\" (log: banco [Lixeira_013,Banco_027])\n")
rep("        static Mesh caixa;\n",
    "        /// <summary>O colisor é de um banco (nome dele ou de até 2 pais começa por \"banco\" ou contém \"_banco\"/\"bench\").</summary>\n"
    "        static bool EhBanco(Transform t)\n"
    "        {\n"
    "            for (int i = 0; i < 3 && t != null; i++, t = t.parent)\n"
    "            {\n"
    "                var n = t.name.ToLowerInvariant();\n"
    "                if (n.StartsWith(\"banco\") || n.Contains(\"_banco\") || n.Contains(\"bench\")) return true;\n"
    "            }\n"
    "            return false;\n"
    "        }\n\n"
    "        static Mesh caixa;\n")
rep("                if (ResolverAltura(an, out float falta, out int nv))\n"
    "                {\n"
    "                    float d = falta + ALTURA_FOLGA; alturaDireta = Mathf.Clamp(pes.ElevacaoAplicada + d, SUBIDA_MIN, SUBIDA_MAX); alturaPassos++;\n"
    "                    if ((alturaPassos >= 2 && Mathf.Abs(d) < 0.001f) || alturaPassos >= 6) alturaResolvida = true;\n",
    "                if (ResolverAltura(an, out float falta, out int nv))\n"
    "                {\n"
    "                    float d = falta + ALTURA_FOLGA; alturaDireta = Mathf.Clamp(pes.ElevacaoAplicada + d, SUBIDA_MIN, SUBIDA_MAX); alturaPassos++;\n"
    "                    // 26/11/2026 (P04 SENTAR): com a altura certa, corpo dentro do banco (encosto) -> 2 cm para a frente; mão abaixo do tampo -> sobe pelo braço\n"
    "                    bool limpo = Mathf.Abs(d) < 0.001f && dentroCorpo == 0 && fundoMao[0] <= 0f && fundoMao[1] <= 0f;\n"
    "                    if (Mathf.Abs(d) < 0.005f)\n"
    "                    {\n"
    "                        if (dentroCorpo > 0) frenteDireta = Mathf.Min(FRENTE_MAX, frenteDireta + 0.02f);\n"
    "                        for (int k = 0; k < 2; k++) if (fundoMao[k] > 0f) pes.maoSobe[k] = Mathf.Min(0.10f, pes.maoSobe[k] + fundoMao[k]);\n"
    "                    }\n"
    "                    if ((alturaPassos >= 2 && limpo) || alturaPassos >= 16) alturaResolvida = true;\n"
    "                    Debug.Log($\"[Assento] {name} em {lugar.nome}: corpo dentro {dentroCorpo}, mãos {fundoMao[0] * 1000f:F0}/{fundoMao[1] * 1000f:F0} mm -> frente {frenteDireta * 100f:F0} cm, mãos sobem {pes.maoSobe[0] * 1000f:F0}/{pes.maoSobe[1] * 1000f:F0} mm\");\n")
rep("            float alvoS = vale ? subidaMed : alturaPassos > 0 ? alturaDireta : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : 0f;",
    "            float alvoS = vale ? subidaMed : alturaPassos > 0 ? alturaDireta : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : alturaPassos > 0 ? frenteDireta : 0f;")
rep("&& (alturaPassos == 0 || Mathf.Abs(subidaSuave - alturaDireta) < 1e-4f))",
    "&& (alturaPassos == 0 || (Mathf.Abs(subidaSuave - alturaDireta) < 1e-4f && Mathf.Abs(frenteSuave - frenteDireta) < 1e-4f)))")
rep("        float alturaDireta, alturaProx; int alturaPassos; bool alturaResolvida;\n",
    "        float alturaDireta, alturaProx, frenteDireta; int alturaPassos, dentroCorpo; bool alturaResolvida; readonly float[] fundoMao = new float[2];\n")
rep("            if (l != lugar) { lugar = l; alturaPassos = 0; alturaResolvida = false; Medido = false;",
    "            if (l != lugar) { lugar = l; alturaPassos = 0; alturaResolvida = false; frenteDireta = 0f; Medido = false;")
rep("                subidaSuave = frenteSuave = 0f; sentadoHa = 0f; alturaPassos = 0; alturaResolvida = false;\n",
    "                subidaSuave = frenteSuave = 0f; sentadoHa = 0f; alturaPassos = 0; alturaResolvida = false; frenteDireta = 0f;\n")
# ResolverAltura: segunda passada (corpo sem as mãos contra o banco inteiro; mãos contra o tampo), já com a altura que falta
rep("                    n++; if (topo - w.y > falta) falta = topo - w.y;\n"
    "                }\n"
    "            }\n"
    "            return n >= 8;\n",
    "                    n++; if (topo - w.y > falta) falta = topo - w.y;\n"
    "                }\n"
    "            }\n"
    "            dentroCorpo = 0; fundoMao[0] = fundoMao[1] = 0f;\n"
    "            if (n < 8) return false;\n"
    "            var sobe = Vector3.up * (falta + ALTURA_FOLGA);\n"
    "            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())\n"
    "            {\n"
    "                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;\n"
    "                var mv = Maos(smr);\n"
    "                smr.BakeMesh(bake, true);\n"
    "                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;\n"
    "                for (int i = 0; i < vs.Length; i++)\n"
    "                {\n"
    "                    var w = M.MultiplyPoint3x4(vs[i]) + sobe;\n"
    "                    if (mv != null && i < mv.Length && mv[i] != 0)\n"
    "                    {\n"
    "                        if (g.Dentro(w) && g.TopoAbaixo(w + Vector3.up * 0.10f, 0.12f, out float tp) && TampoDoAssento(tp)) fundoMao[mv[i] - 1] = Mathf.Max(fundoMao[mv[i] - 1], tp - w.y + ALTURA_FOLGA);\n"
    "                        continue;\n"
    "                    }\n"
    "                    if (g.Dentro(w)) dentroCorpo++;\n"
    "                }\n"
    "            }\n"
    "            return true;\n")
io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
print("banco: lixeira fora, encosto e mãos aplicados")

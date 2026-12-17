# 25/11/2026 (P04 SENTAR, banco): em AssentoNpc.cs (argv[1]) a altura de quem senta no banco passa a ser medida de uma vez na malha contra as faces
# de CIMA do assento (o juiz da cadeira), quando a medida completa nao vale ou nao chega: pelve/coxas a +2 mm do tampo, repetida ate duas medidas
# concordarem, e congelada. Medido no sentarb2: 595 quadros sentado sem "Medido", altura so pela estimativa dos ossos, pelve -47,5 mm.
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


rep("            if (l != lugar) { lugar = l; Medido = false;",
    "            if (l != lugar) { lugar = l; alturaPassos = 0; alturaResolvida = false; Medido = false;")
rep("                subidaSuave = frenteSuave = 0f; sentadoHa = 0f;\n",
    "                subidaSuave = frenteSuave = 0f; sentadoHa = 0f; alturaPassos = 0; alturaResolvida = false;\n")
rep("            float alvoS = vale ? subidaMed : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : 0f;",
    "            // 25/11/2026 (P04 SENTAR): sem solução provada, a altura vem da malha contra as faces de cima do assento (não da estimativa dos ossos)\n"
    "            if (!vale && sentado && sentadoHa >= ALTURA_ESPERA && !alturaResolvida && Time.time >= alturaProx && (alturaPassos == 0 || Mathf.Abs(subidaSuave - alturaDireta) < 1e-4f))\n"
    "            {\n"
    "                alturaProx = Time.time + 0.3f;\n"
    "                if (ResolverAltura(an, out float falta, out int nv))\n"
    "                {\n"
    "                    float d = falta + ALTURA_FOLGA; alturaDireta = Mathf.Clamp(pes.ElevacaoAplicada + d, SUBIDA_MIN, SUBIDA_MAX); alturaPassos++;\n"
    "                    if ((alturaPassos >= 2 && Mathf.Abs(d) < 0.001f) || alturaPassos >= 6) alturaResolvida = true;\n"
    "                    Debug.Log($\"[Assento] {name} em {lugar.nome}: altura pela malha, passo {alturaPassos}{(alturaResolvida ? \" CONGELADO\" : \"\")}: pelve {-falta * 1000f:F1} mm do tampo ({nv} vértices) -> subida {alturaDireta * 100f:F1} cm\");\n"
    "                }\n"
    "            }\n"
    "            float alvoS = vale ? subidaMed : alturaPassos > 0 ? alturaDireta : (sentado ? Provisoria(an) : 0f), alvoF = vale ? frenteMed : 0f;")
rep("        static bool CorpoVisivel(Animator an)\n",
    "        /// <summary>P04 SENTAR: s sentado antes da altura pela malha; m que a pelve fica acima do tampo.</summary>\n"
    "        public static float ALTURA_ESPERA = 1.0f, ALTURA_FOLGA = 0.002f;\n"
    "        float alturaDireta, alturaProx; int alturaPassos; bool alturaResolvida;\n\n"
    "        /// <summary>Quanto falta (m) para o vértice mais baixo da pelve/coxas, como está AGORA na malha, ficar no tampo sob ele (faces de cima do assento).</summary>\n"
    "        bool ResolverAltura(Animator an, out float falta, out int n)\n"
    "        {\n"
    "            falta = float.NegativeInfinity; n = 0;\n"
    "            var g = GradeAssento.DoBanco(lugar, out _); if (g == null) return false;\n"
    "            if (bake == null) bake = new Mesh();\n"
    "            foreach (var smr in an.GetComponentsInChildren<SkinnedMeshRenderer>())\n"
    "            {\n"
    "                if (!smr.enabled || !smr.gameObject.activeInHierarchy || smr.sharedMesh == null) continue;\n"
    "                var pv = Pelve(smr); if (pv == null) continue;\n"
    "                smr.BakeMesh(bake, true);\n"
    "                var M = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one); var vs = bake.vertices;\n"
    "                for (int i = 0; i < vs.Length && i < pv.Length; i++)\n"
    "                {\n"
    "                    if (!pv[i]) continue; var w = M.MultiplyPoint3x4(vs[i]);\n"
    "                    if (!g.TopoAbaixo(w, 0.45f, out float topo) || !TampoDoAssento(topo)) continue;\n"
    "                    n++; if (topo - w.y > falta) falta = topo - w.y;\n"
    "                }\n"
    "            }\n"
    "            return n >= 8;\n"
    "        }\n\n"
    "        static bool CorpoVisivel(Animator an)\n")
io.open(f, "w", encoding="utf-8", newline="").write(s.replace("\n", "\r\n") if crlf else s)
print("banco: altura pela malha aplicada")

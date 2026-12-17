# 1A v2: aplica as mudanças nas cópias de tools/pipas_3varetas/1A/unity2 (partindo de antes2 = Assets atual)
import os
B = "D:/Pipa Verse/Pipa-Verse/tools/pipas_3varetas/1A"
U = B + "/unity2/Scripts/"

def troca(p, old, new, n=1):
    s = open(U + p, encoding="utf-8", newline="").read()
    NL, CRLF = chr(10), chr(13) + chr(10)
    if s.count(old) == 0 and s.count(old.replace(NL, CRLF)) == n:   # arquivo com CRLF: segue o arquivo
        old, new = old.replace(NL, CRLF), new.replace(NL, CRLF)
    assert s.count(old) == n, (p, s.count(old), old[:80])
    s = s.replace(old, new)
    open(U + p, "w", encoding="utf-8", newline="").write(s)

def base(p):
    import shutil
    shutil.copy(B + "/antes2/" + os.path.basename(p), U + p)

for p in ("PipasModelos.cs", "Demo/Missao.cs", "JogoCapitulo2Desafio.cs", "Rival.cs", "Pipa.cs"):
    base(p)

# ---------------- PipasModelos
s = open(U + "PipasModelos.cs", encoding="utf-8", newline="").read()
a = s.index("        // ------------------------------------------------------------------ empinadores")
b = s.index("        /// <summary>As pipas-modelo como skins")
s = s[:a] + open(B + "/v2_novo_bloco.cs.txt", encoding="utf-8").read() + s[b:]
open(U + "PipasModelos.cs", "w", encoding="utf-8", newline="").write(s)
troca("PipasModelos.cs",
      'static void RegistrarSoltar() => CargaCidade.AoSair("PipasModelos", () => { prefabs.Clear(); pedidos.Clear(); usos.Clear(); });',
      'static void RegistrarSoltar() => CargaCidade.AoSair("PipasModelos", () => { prefabs.Clear(); pedidos.Clear(); usos.Clear(); SoltarTingidas(); });   // 11/11: + velas tingidas')

# ---------------- Missao (CriarEmpinador)
troca("Demo/Missao.cs", """                // 11/11/2026 (agente 1A, Eduardo: 3 varetas predominantes, personalizadas raras, nenhuma de 2 varetas): ParaNpc dá ~85 %
                // de pipas de 3 varetas e ~15 % de personalizadas (Resources/PipasModelos/npc_distribuicao.json). Sem catálogo, a
                // pipa realista de 3 varetas (raia) na cor sorteada — nunca a clássica de 2 varetas do construtor.
                var modeloNpc = PipasModelos.ParaNpc();
                if (modeloNpc != null) kite.TrocarModeloRef(modeloNpc);
                else kite.TrocarModelo(PipasModelos.PipaRealistaNpc, null, cor, cor);
""", """                // 11/11/2026 (agente 1A, Eduardo: "Fica somente o formato [quadrada] [...] Coloca rabiola em todas. Sorteia tudo."):
                // ~85 % quadradas de 3 varetas, ~15 % personalizadas; modelo, cor da vela (quadrada lisa) e cores da rabiola sorteados
                // sem repetir o vizinho; rabiola com física em toda pipa cujo modelo não traz cauda (Resources/PipasModelos/npc_distribuicao.json)
                var escolha = PipasModelos.SortearNpc();
                if (escolha.modelo != null) PipasModelos.AplicarNpc(kite, escolha);
                else Debug.LogError("[Missao] sem catálogo de pipas-modelo: " + nome + " fica sem a pipa sorteada");
""")

# ---------------- Desafio (5 crianças)
troca("JogoCapitulo2Desafio.cs", """                // 11/11/2026 (agente 1A, Eduardo: a pipa de 2 varetas sai; a de 3 varetas é a da molecada): as cores do roteiro ficam,
                // na pipa realista de 3 varetas (PipasModelos.PipaRealistaNpc = "raia_fina"), com a mesma rabiola
                kite.TrocarModelo(PipasModelos.PipaRealistaNpc, null, cores[i], cores[i]);
""", """                // 11/11/2026 (agente 1A, Eduardo: "Fica somente o formato" quadrado): as cores do roteiro ficam, na quadrada de 3 varetas
                // de vela lisa (npc_distribuicao.quadradaHistoria) tingida na cor de cada um; a rabiola é a do próprio modelo
                PipasModelos.AplicarNpc(kite, new PipasModelos.EscolhaNpc { modelo = PipasModelos.Distribuicao.quadradaHistoria, tingir = true,
                    cor = cores[i], rabiolaA = cores[i], rabiolaB = new Color(0.98f, 0.97f, 0.94f) });
""")

# ---------------- Rival: tail
troca("Rival.cs", """            kite.tail = !kite.EhModeloRef;
""", """            // 11/11/2026 (Eduardo: "Coloca rabiola em todas"): a pipa-modelo sem cauda no modelo também leva a rabiola com física
            kite.tail = !kite.EhModeloRef || !PipasModelos.TemCauda(kite.ModeloAtual.Substring(4));
""")

# ---------------- Pipa.cs (mínimo: cor da vela tingida sobrevive a montar/desmontar/copiar)
troca("Pipa.cs", """        public bool EhModeloRef => ModeloAtual.StartsWith("ref:");
""", """        public bool EhModeloRef => ModeloAtual.StartsWith("ref:");

        /// <summary>11/11/2026 (agente 1A): cor da vela da pipa-modelo de vela lisa (NPC, <see cref="PipasModelos.AplicarNpc"/>); nulo = a do modelo.</summary>
        public Color? CorVelaRef;
""")
troca("Pipa.cs", """        void AplicarAcabamentoPecas()
        {
            if (kiteMesh == null) return;
""", """        void AplicarAcabamentoPecas()
        {
            if (kiteMesh == null) return;
            if (CorVelaRef.HasValue && EhModeloRef) PipasModelos.TingirVela(kiteMesh.gameObject, ModeloAtual.Substring(4), CorVelaRef.Value);   // 11/11 (1A)
""")
troca("Pipa.cs", "CorVela = de.CorVela; CorBaixo = de.CorBaixo; tail = de.tail;",
      "CorVela = de.CorVela; CorBaixo = de.CorBaixo; tail = de.tail; CorVelaRef = de.CorVelaRef;   // 11/11 (1A): + vela tingida")
print("ok")

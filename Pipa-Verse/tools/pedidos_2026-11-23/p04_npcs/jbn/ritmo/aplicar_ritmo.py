# 26/11/2026 (ANDAR_NPCS, ordem do dono: ninguém desliza) — UMA função para o ritmo do andar/correr dos NPCs.
#   Personagem.RitmoParaVelocidade(clipe, velocidade) = velocidade ÷ velocidade natural do clipe NESTE corpo (já na escala dele), a mesma conta do
#   jogador (Jogador.cs:770–771), com o mesmo teto (PersonagemMovel.RITMO_CORRER_MAX = 2,2). Todos os caminhos que tocam andar/correr em NPC passam a
#   chamá-la; nenhum fica com número próprio:
#     Morador.cs:340–341 (teto era 1,8) · Mundo/NavegacaoNpc.cs:345–346 (teto 1,6) e :300 (fuga: dividia por 3,5 fixo, 0,7…1,4) ·
#     Demo/PersonagemMovel.cs:142 e :148 · FutebolPES/PeladaPES.cs:257–258 (piso 0,6, teto 1,6) e :836–840 · Mundo/RecolherNoite.cs:260–261 (piso 0,6) ·
#     Mundo/MultidaoGenies.cs:98–99 (piso 0,6). EmpinarComoJogador e AgendaNpc não tocam andar/correr: andam pelo PersonagemMovel/NavegacaoNpc.
#   PISO: fica o de 25/11 (PersonagemMovel.RITMO_MIN = 0,08), NÃO o 0,6 do jogador: o NPC anda a 0,8–1,2 m/s com um clipe de ~2,7 m/s × escala
#   (ritmo 0,3–0,5); com piso 0,6 o pé iria a 1,6 m/s com o corpo a 0,8 (é o defeito que RecolherNoite, MultidaoGenies e PeladaPES.Andar têm hoje).
# Aplica e desfaz SÓ as próprias linhas (lê o arquivo como está agora; o que outro agente gravou fica). Cópia datada em ../../antes/.
# Só com a trava do Unity e o editor FECHADO.   Uso: python -I aplicar_ritmo.py | --desfazer | --conferir     (JBN_S = outra pasta Scripts, para ensaio)
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
I12, I16, I20 = " " * 12, " " * 16, " " * 20
FUNCAO = '''        /// <summary>26/11/2026 (ANDAR_NPCS, ordem do dono: ninguém desliza): ritmo do clipe de andar/correr para o corpo que vai a
        /// <paramref name="velocidade"/> m/s — a MESMA conta do jogador (Jogador.cs:770–771): velocidade ÷ velocidade natural do clipe neste corpo
        /// (já na escala dele), com o mesmo teto. Todo caminho que toca andar/correr em NPC chama esta função; nenhum tem número próprio.
        /// O piso é o de 25/11 (PersonagemMovel.RITMO_MIN): com o 0,6 do jogador o NPC que anda a 0,8 m/s teria o pé a 1,6 m/s.</summary>
        public float RitmoParaVelocidade(string clipe, float velocidade)
        {
            float nat = VelocidadeNatural(clipe) ?? (Resolver(clipe) == "correr" ? 3.5f : 1.5f);
            return Mathf.Clamp(velocidade / Mathf.Max(0.05f, nat), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, PipaVerse.Demo.PersonagemMovel.RITMO_CORRER_MAX);
        }

'''
ANCORA = "        public MovRaiz MovimentoRaiz(string nome)" + LF
# (arquivo, texto de antes, texto de depois) — cada um aparece UMA vez no arquivo
TROCAS = [
    ("Personagem.cs", ANCORA, FUNCAO + ANCORA),
    ("Morador.cs",
     "float natural = m.VelocidadeNatural(a) ?? 1.5f;" + LF + I16 + "m.Tocar(a, 0.35f, Mathf.Clamp(speedNow / natural, PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.8f));",
     "m.Tocar(a, 0.35f, m.RitmoParaVelocidade(a, speedNow));   /* 26/11 ANDAR_NPCS: função única */"),
    ("Mundo/NavegacaoNpc.cs",
     "float nat = p.VelocidadeNatural(a) ?? 1.4f;" + LF + I20 + "p.Tocar(a, 0.3f, Mathf.Clamp(vel / Mathf.Max(0.3f, nat), PipaVerse.Demo.PersonagemMovel.RITMO_MIN, 1.6f));",
     "p.Tocar(a, 0.3f, p.RitmoParaVelocidade(a, vel));   /* 26/11 ANDAR_NPCS: função única */"),
    ("Mundo/NavegacaoNpc.cs",
     'p.Tocar(vf.magnitude > 0.5f ? "correr" : "idle_peso", 0.2f, Mathf.Clamp(vf.magnitude / 3.5f, 0.7f, 1.4f));',
     'p.Tocar(vf.magnitude > 0.5f ? "correr" : "idle_peso", 0.2f, vf.magnitude > 0.5f ? p.RitmoParaVelocidade("correr", vf.magnitude) : 0.7f);   /* 26/11 ANDAR_NPCS: era ÷ 3,5 fixo */'),
    ("Demo/PersonagemMovel.cs",
     "personagem.Tocar(animCorrer, 0.25f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(animCorrer) ?? 5f), RITMO_CORRER_MIN, RITMO_CORRER_MAX));",
     "personagem.Tocar(animCorrer, 0.25f, personagem.RitmoParaVelocidade(animCorrer, speedNow));   /* 26/11 ANDAR_NPCS: função única */"),
    ("Demo/PersonagemMovel.cs",
     "personagem.Tocar(a, 0.3f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(a) ?? 1.5f), RITMO_MIN, 1.8f)",
     "personagem.Tocar(a, 0.3f, personagem.RitmoParaVelocidade(a, speedNow)"),
    ("FutebolPES/PeladaPES.cs",
     'float nat = p != null ? (p.VelocidadeNatural(a) ?? (a == "correr" ? 3.5f : 1.4f)) : 1.4f;' + LF + I12
     + 'p?.Tocar(rota.Count > 0 ? a : "idle_peso", 0.25f, rota.Count > 0 ? Mathf.Clamp(vel / Mathf.Max(0.3f, nat), 0.6f, 1.6f) : 1f);',
     'p?.Tocar(rota.Count > 0 ? a : "idle_peso", 0.25f, rota.Count > 0 && p != null ? p.RitmoParaVelocidade(a, vel) : 1f);   /* 26/11 ANDAR_NPCS: função única */'),
    ("FutebolPES/PeladaPES.cs",
     'v.p?.Tocar(a, 0.2f, a == "idle_peso" ? 1f : a == "correr" ? Mathf.Clamp(p.vel / Mathf.Max(0.3f, nat), Demo.PersonagemMovel.RITMO_CORRER_MIN, Demo.PersonagemMovel.RITMO_CORRER_MAX)'
     + LF + I16 + ": Mathf.Clamp(p.vel / Mathf.Max(0.3f, nat), Demo.PersonagemMovel.RITMO_MIN, 1.8f));",
     'v.p?.Tocar(a, 0.2f, a == "idle_peso" || v.p == null ? 1f : v.p.RitmoParaVelocidade(a, p.vel));   /* 26/11 ANDAR_NPCS: função única */'),
    ("FutebolPES/PeladaPES.cs",
     I12 + 'float nat = v.p != null ? (v.p.VelocidadeNatural(a) ?? (a == "correr" ? 3.5f : 1.4f)) : 1.4f;' + LF, ""),
    ("Mundo/RecolherNoite.cs",
     "float nat = mo != null ? mo.VelocidadeNatural(anda) ?? 1.3f : 1.3f;" + LF + I12 + "mo?.Tocar(anda, 0.35f, Mathf.Clamp(A.velocidadeAndar / nat, 0.6f, 1.6f));",
     "mo?.Tocar(anda, 0.35f, mo != null ? mo.RitmoParaVelocidade(anda, A.velocidadeAndar) : 1f);   /* 26/11 ANDAR_NPCS: função única (piso era 0,6) */"),
    ("Mundo/MultidaoGenies.cs",
     'float nat = m.p.VelocidadeNatural("andar") ?? 1.4f;' + LF + I16 + 'm.p.Tocar("andar", 0.25f, Mathf.Clamp(vel[k] / Mathf.Max(0.3f, nat), 0.6f, 1.6f));',
     'm.p.Tocar("andar", 0.25f, m.p.RitmoParaVelocidade("andar", vel[k]));   /* 26/11 ANDAR_NPCS: função única (piso era 0,6) */'),
]
# a linha "float nat" da PeladaPES:836 só some DEPOIS de a 839–840 deixar de usá-la; ao desfazer volta ANTES (ordem inversa). Ela é reposta pela âncora abaixo.
PEL_NAT = I12 + 'float nat = v.p != null ? (v.p.VelocidadeNatural(a) ?? (a == "correr" ? 3.5f : 1.4f)) : 1.4f;' + LF
PEL_ANCORA = I12 + "if (v.animLoco != a) { v.toc.Soltar(); v.animLoco = a; }" + LF


def ler(p):
    raw = open(p, "rb").read(); t = raw.decode("utf-8-sig"); return t.replace(CRLF, LF), raw.startswith(BOM), CRLF in t


def gravar(p, s, bom, crlf):
    if crlf: s = s.replace(LF, CRLF)
    open(p, "wb").write((BOM if bom else b"") + s.encode("utf-8"))


def main():
    desfazer = "--desfazer" in sys.argv; conferir = "--conferir" in sys.argv
    arqs = {}
    for rel, _, _ in TROCAS:
        if rel not in arqs: arqs[rel] = ler(os.path.join(S, rel))
    txt = {rel: v[0] for rel, v in arqs.items()}
    aplicado = "public float RitmoParaVelocidade(string clipe, float velocidade)" in txt["Personagem.cs"]
    if conferir: print("APLICADO" if aplicado else "NÃO APLICADO"); return 0
    if desfazer and not aplicado: print("nada a desfazer (a função não está no Personagem.cs)"); return 0
    if not desfazer and aplicado: print("já aplicado — nada feito"); return 0
    # tudo conferido ANTES de gravar qualquer arquivo
    novo = dict(txt)
    for rel, a, b in (reversed(TROCAS) if desfazer else TROCAS):
        de, para = (b, a) if desfazer else (a, b)
        if de == "":   # repor a linha apagada da PeladaPES antes da âncora
            n = novo[rel].count(PEL_ANCORA)
            if n != 1: print(f"PARO sem gravar nada: âncora da PeladaPES aparece {n}× (esperado 1)"); return 3
            novo[rel] = novo[rel].replace(PEL_ANCORA, PEL_NAT + PEL_ANCORA); continue
        n = novo[rel].count(de)
        if n != 1: print(f"PARO sem gravar nada: em {rel} o trecho aparece {n}× (esperado 1): {de[:90]!r}"); return 3
        novo[rel] = novo[rel].replace(de, para)
    if not desfazer:
        os.makedirs(ANTES, exist_ok=True)
        for rel in arqs: shutil.copyfile(os.path.join(S, rel), os.path.join(ANTES, os.path.basename(rel)[:-3] + "_2026-11-26_antes_ritmo_unico.cs"))
    for rel, (_, bom, crlf) in arqs.items(): gravar(os.path.join(S, rel), novo[rel], bom, crlf)
    print(("DESFEITO" if desfazer else "APLICADO") + f": {len(TROCAS)} trechos em {len(arqs)} arquivos ({', '.join(arqs)})"); return 0


sys.exit(main())

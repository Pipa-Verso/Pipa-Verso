# 26/11/2026 (ANDAR_NPCS): PACOTE — juntas dos NPCs dentro da lei no correr e no futebol, e ritmo do correr na faixa do jogador.
#  1) Personagem.cs            + public string ClipeReal (o limite precisa saber o clipe REAL, não o rótulo)
#  2) Demo/PersonagemMovel.cs  ritmo do correr 0,7…1,6 -> RITMO_CORRER_MIN…RITMO_CORRER_MAX = 0,6…2,2 (a faixa do Jogador.cs:771)
#  3) Avatar/LimitePernasNpc.cs  arquivo MEU (criado em 25/11): versão nova (pacote/LimitePernasNpc.cs), ligada, ordem 20600 (depois do TocadorPES)
# DESFAZER SÓ AS MINHAS LINHAS: 1) e 2) são revertidos linha a linha no arquivo como estiver na hora (o que outro agente gravou depois fica);
#  3) só é devolvido se o arquivo ainda for exatamente o que este script gravou — senão recusa e avisa. Cópias datadas em ../../antes/ só como segurança.
# Só com a trava do Unity e o editor FECHADO. Uso: python -I aplicar_pacote.py | --desfazer
import os, sys, shutil, hashlib
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ANTES = os.environ.get("JBN_ANTES") or os.path.normpath(os.path.join(AQUI, "..", "..", "antes"))
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
PERS, MOVEL, LIM = os.path.join(S, "Personagem.cs"), os.path.join(S, "Demo", "PersonagemMovel.cs"), os.path.join(S, "Avatar", "LimitePernasNpc.cs")
PELADA = os.path.join(S, "FutebolPES", "PeladaPES.cs")
#  4) Personagem.cs            NaturalAndarNovoNpc 2,30 -> 2,49 e NaturalCorrerNpc = 2,29 (só NPC; as duas × escala do corpo)
#  5) Demo/PersonagemMovel.cs  quem corre é limitado ao que o clipe aguenta no teto do ritmo (+10 %)
#  6) FutebolPES/PeladaPES.cs  recruta que se desloca fora dos lances anda/corre com as animações do jogador (chave LocomocaoDoJogador)
NOVO_LIM = os.path.join(AQUI, "LimitePernasNpc.cs"); COPIA_LIM = os.path.join(ANTES, "LimitePernasNpc_2026-11-26_antes_pacote.cs")
TROCAS = {
    PERS: [("        public string Animacao { get; private set; }\n",
            "        public string Animacao { get; private set; }\n"
            "        /// <summary>26/11/2026 (ANDAR_NPCS): nome do clipe que está de fato tocando (o rótulo pedido fica em <see cref=\"Animacao\"/>).</summary>\n"
            "        public string ClipeReal => nomeReal;\n"
            "        /// <summary>26/11/2026 (ANDAR_NPCS): velocidade natural (m/s, avatar na escala 1) do \"correr\" no NPC — multiplica pela escala do corpo,\n"
            "        /// como a do andar. Mediana do recuo do pé de apoio ÷ ritmo ÷ escala nos NPCs de perto (Lívia 2,67; Ana 1,90). O jogador não usa.</summary>\n"
            "        public static float NaturalCorrerNpc = 2.29f;\n"),
           # velocidade natural do andar_jogador no NPC: 2,30 -> 2,49 (recuo do pé de apoio ÷ ritmo ÷ escala em 14 NPCs: 2,42…2,53)
           ("public static float NaturalAndarNovoNpc = 2.30f;", "public static float NaturalAndarNovoNpc = 2.49f;"),
           ("            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;\n",
            "            if (npcGenies && real == \"correr\" && NaturalCorrerNpc > 0.05f) return NaturalCorrerNpc * (animator != null ? animator.transform.lossyScale.y : 1f);   // 26/11 ANDAR_NPCS: só NPC\n"
            "            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;\n")],
    PELADA: [("        void Continuo(Vaga v, SeletorClipesPES.Pedido p)\n",
              "        /// <summary>26/11/2026 (ANDAR_NPCS, ordem do dono: ninguém desliza; usar nos NPCs as animações do jogador): fora dos lances de bola, o recruta que\n"
              "        /// se desloca a mais de 0,35 m/s anda/corre com o andar/correr do jogador (ritmo = velocidade ÷ velocidade natural × escala do corpo), no lugar\n"
              "        /// do laço de locomoção do PES. Chute, domínio, condução (quadro do motor) e o parado continuam com os clipes do futebol.</summary>\n"
              "        public static bool LocomocaoDoJogador = false;\n"
              "        void Continuo(Vaga v, SeletorClipesPES.Pedido p)\n"),
             ("            if (c != null)\n", "            if (c != null && !(LocomocaoDoJogador && v != Humana && c.laco && p.quadroMotor < 0f && p.vel > 0.35f))\n"),
             ("            v.p?.Tocar(a, 0.2f, a == \"idle_peso\" ? 1f : Mathf.Clamp(p.vel / Mathf.Max(0.3f, nat), 0.6f, 1.8f));",
              "            v.p?.Tocar(a, 0.2f, a == \"idle_peso\" ? 1f : a == \"correr\" ? Mathf.Clamp(p.vel / Mathf.Max(0.3f, nat), Demo.PersonagemMovel.RITMO_CORRER_MIN, Demo.PersonagemMovel.RITMO_CORRER_MAX)\n"
              "                : Mathf.Clamp(p.vel / Mathf.Max(0.3f, nat), Demo.PersonagemMovel.RITMO_MIN, 1.8f));   // 26/11 ANDAR_NPCS: era 0,6…1,8 para os dois")],
    MOVEL: [("personagem.Tocar(animCorrer, 0.25f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(animCorrer) ?? 5f), 0.7f, 1.6f));",
             "personagem.Tocar(animCorrer, 0.25f, Mathf.Clamp(speedNow / (personagem.VelocidadeNatural(animCorrer) ?? 5f), RITMO_CORRER_MIN, RITMO_CORRER_MAX));"),
            ("        public static float RITMO_MIN = 0.08f;\n",
             "        public static float RITMO_MIN = 0.08f;\n"
             "        /// <summary>26/11/2026 (ANDAR_NPCS): ritmo do clipe de correr na faixa em que o jogador o usa (Jogador.cs:771). Era 0,7…1,6.</summary>\n"
             "        public static float RITMO_CORRER_MIN = 0.6f, RITMO_CORRER_MAX = 2.2f;\n"
             "        /// <summary>26/11/2026 (ANDAR_NPCS): quem corre não vai mais rápido do que o clipe de correr aguenta no teto do ritmo (+10 %): acima disso\n"
             "        /// as pernas não acompanham e o pé desliza. Ex.: empinador atrás de pipa pedia 5,4 m/s; com o corpo dele dá ~4,7 m/s.</summary>\n"
             "        public static bool LIMITAR_VEL_AO_CLIPE = false; public static float FOLGA_VEL_CLIPE = 1.1f;\n"),
            ("            agente.speed = velocidade;\n",
             "            if (LIMITAR_VEL_AO_CLIPE && velocidade > 3.2f && personagem != null) { float nat = personagem.VelocidadeNatural(animCorrer) ?? 0f; if (nat > 0.05f) velocidade = Mathf.Min(velocidade, Mathf.Max(3.3f, FOLGA_VEL_CLIPE * RITMO_CORRER_MAX * nat)); }   // 26/11 ANDAR_NPCS\n"
             "            agente.speed = velocidade;\n")],
}


def ler(p):
    raw = open(p, "rb").read(); t = raw.decode("utf-8-sig"); return t.replace(CRLF, LF), raw.startswith(BOM), CRLF in t


def gravar(p, s, bom, crlf):
    if crlf: s = s.replace(LF, CRLF)
    open(p, "wb").write((BOM if bom else b"") + s.encode("utf-8"))


def md5(p): return hashlib.md5(open(p, "rb").read()).hexdigest()


desfazer = "--desfazer" in sys.argv
textos = {}
for p, trocas in TROCAS.items():   # confere TUDO antes de gravar qualquer coisa
    s, bom, crlf = ler(p)
    for a, b in trocas:
        de, para = (b, a) if desfazer else (a, b)
        assert s.count(de) == 1, (os.path.basename(p), s.count(de), de[:80]); s = s.replace(de, para)
    textos[p] = (s, bom, crlf)
if desfazer:
    assert os.path.exists(COPIA_LIM), "sem a cópia do LimitePernasNpc.cs"
    if md5(LIM) != md5(NOVO_LIM): print("NÃO desfiz: Avatar/LimitePernasNpc.cs não é mais o arquivo que este script gravou (alguém mexeu). Nada foi alterado."); sys.exit(1)
    for p, (s, bom, crlf) in textos.items(): gravar(p, s, bom, crlf)
    shutil.copyfile(COPIA_LIM, LIM); print("desfeito: Personagem.cs e PersonagemMovel.cs só nas linhas do pacote; LimitePernasNpc.cs devolvido"); sys.exit(0)
os.makedirs(ANTES, exist_ok=True)
for p in TROCAS: shutil.copyfile(p, os.path.join(ANTES, os.path.splitext(os.path.basename(p))[0] + "_2026-11-26_antes_pacote.cs"))
shutil.copyfile(LIM, COPIA_LIM)
for p, (s, bom, crlf) in textos.items(): gravar(p, s, bom, crlf)
shutil.copyfile(NOVO_LIM, LIM)
print("aplicado: Personagem.cs (+ClipeReal), Demo/PersonagemMovel.cs (ritmo do correr 0,6…2,2), Avatar/LimitePernasNpc.cs (limites ligados, ordem 20600)")

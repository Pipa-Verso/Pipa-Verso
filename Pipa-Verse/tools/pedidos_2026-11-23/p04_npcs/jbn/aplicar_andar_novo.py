# 25/11/2026 (JOGADOR-BIO, ordem do coordenador 21:10): opção 1 ATRÁS DE CHAVE DESLIGADA — Personagem.NpcAndarNovo (padrão false).
# Com a chave ligada, o NPC Genies que resolveria "andar" (e os rótulos andar_*) toca "andar_jogador"; a velocidade natural desse clipe no NPC
# vem de Personagem.NaturalAndarNovoNpc × escala do corpo, então quem chama Tocar (Morador, NavegacaoNpc, PersonagemMovel…) escala o ritmo sozinho.
# Jogador e clipes intactos. Só com a trava do Unity e o editor FECHADO. Cópia datada em ../antes/.
#   python -I aplicar_andar_novo.py [--desfazer]
import os, sys, shutil
AQUI = os.path.dirname(os.path.abspath(__file__))
S = os.environ.get("JBN_S") or os.path.normpath(os.path.join(AQUI, "..", "..", "..", "..", "PipaVerse-Unity63", "Assets", "PipaVerse", "Scripts"))
ARQ = os.path.join(S, "Personagem.cs"); COPIA = os.path.join(AQUI, "..", "antes", "Personagem_2026-11-25_antes_npc_andar_novo.cs")
if "--desfazer" in sys.argv: shutil.copyfile(COPIA, ARQ); print("desfeito"); sys.exit(0)
BOM, CRLF, LF = bytes([0xEF, 0xBB, 0xBF]), chr(13) + chr(10), chr(10)
raw = open(ARQ, "rb").read(); t = raw.decode("utf-8-sig"); tinha_bom, era_crlf = raw.startswith(BOM), CRLF in t; s = t.replace(CRLF, LF)


def troca(a, b):
    global s
    assert s.count(a) == 1, (s.count(a), a[:90]); s = s.replace(a, b)


assert "NpcAndarNovo" not in s, "já aplicado"
shutil.copyfile(ARQ, COPIA)
troca('''        public static readonly Dictionary<string, float> NaturalGenies = new Dictionary<string, float> { { "andar", 0.910f }, { "correr", 2.120f } };
''', '''        public static readonly Dictionary<string, float> NaturalGenies = new Dictionary<string, float> { { "andar", 0.910f }, { "correr", 2.120f } };
        /// <summary>25/11/2026 (JOGADOR-BIO, teste para o dono decidir): ligada, o NPC Genies que tocaria "andar" (e os rótulos andar_*) toca
        /// <see cref="ANDAR_NOVO_NPC"/>, o andar aprovado do jogador (0 juntas fora ao vivo), no lugar do "andar" cru, que tem a perna direita
        /// fora da lei da biomecânica (medidas/biomecanica_npcs_andar.txt). DESLIGADA por padrão: o jogo fica como está.</summary>
        public static bool NpcAndarNovo = false;
        public const string ANDAR_NOVO_NPC = "andar_jogador";
        /// <summary>Velocidade natural (m/s, avatar na escala 1) do andar_jogador no NPC: 2,6 m/s do jogador × (0,910 / 1,21), a mesma razão do
        /// "andar" (1,21 m/s no jogador, 0,910 medido na escala 1). Ajustável; o deslize medido em Play diz se está certa.</summary>
        public static float NaturalAndarNovoNpc = 1.955f;
''')
troca('''            if (humanoideDireto && npcGenies) return Classificar(nome);
''', '''            if (humanoideDireto && npcGenies)
            {
                var c = Classificar(nome);
                return NpcAndarNovo && c == "andar" && porNome.ContainsKey(ANDAR_NOVO_NPC) ? ANDAR_NOVO_NPC : c;   // 25/11 JOGADOR-BIO (chave desligada por padrão)
            }
''')
troca('''            var real = Resolver(nome);
            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;
''', '''            var real = Resolver(nome);
            if (npcGenies && real == ANDAR_NOVO_NPC && NaturalAndarNovoNpc > 0.05f) return NaturalAndarNovoNpc * (animator != null ? animator.transform.lossyScale.y : 1f);   // 25/11 JOGADOR-BIO: só com NpcAndarNovo
            if (real != null && meta.TryGetValue(real, out var m)) return m.velocidadeNatural;
''')
if era_crlf: s = s.replace(LF, CRLF)
open(ARQ, "wb").write((BOM if tinha_bom else b"") + s.encode("utf-8")); print("aplicado em Personagem.cs (chave NpcAndarNovo, desligada)")

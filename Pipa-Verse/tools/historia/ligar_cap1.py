"""Liga o Capítulo 1 no jogo (15/10/2026). Rodar com o Unity FORA do Play."""
import os, shutil
SCR = os.path.join(os.path.dirname(__file__), '..', '..', 'PipaVerse-Unity63', 'Assets', 'PipaVerse', 'Scripts')
BKP = os.path.join(os.path.dirname(__file__), '..', '..', 'Backups')


def edit(rel, pares):
    p = os.path.join(SCR, rel)
    dst = os.path.join(BKP, rel.replace('\\', '_').replace('/', '_') + '.antes-cap1-2026-10-15')
    if not os.path.exists(dst):
        shutil.copy2(p, dst)
    b = open(p, 'rb').read()
    bom = b.startswith(b'\xef\xbb\xbf')
    t = b.decode('utf-8-sig')
    crlf = '\r\n' in t
    t = t.replace('\r\n', '\n')
    for a, c in pares:
        assert a in t, (rel, a[:70])
        t = t.replace(a, c, 1)
    if crlf:
        t = t.replace('\n', '\r\n')
    open(p, 'w', encoding='utf-8-sig' if bom else 'utf-8', newline='').write(t)
    print('ok', rel)


edit('JogoDemo.cs', [
    ("            historia.CarregarCapitulos();\n",
     "            historia.CarregarCapitulos();\n            RegistrarEventosCapitulo1();\n            missao.aoComecarCampanha = () => historia.Continuar();\n"),
    ("            // 15/10/2026: quem saiu no meio do Prólogo volta para o começo dele; quem já fez o Prólogo recebe a pergunta do Digo\n            else if (!estado.campanha.prologoConcluido) IniciarPrologo();",
     "            // 15/10/2026: quem saiu no meio do Prólogo volta para o começo dele; quem já fez o Prólogo recebe a pergunta do Digo\n            else if (!estado.campanha.prologoConcluido) IniciarPrologo();\n            // missão da campanha em andamento: retoma do último passo salvo\n            else if (!string.IsNullOrEmpty(estado.campanha.missao)) { jogador.Teleportar(spawn); missao.SairDoConvite(); historia.Continuar(); }"),
])
edit(os.path.join('Demo', 'Missao.cs'), [
    ("        public void PerguntarTutorialAposPrologo()\n        {",
     "        /// <summary>Começa a campanha (Capítulo 1) — ligado pelo Jogo ao MotorHistoria.</summary>\n        public System.Action aoComecarCampanha;\n\n"
     "        /// <summary>A demo sai do caminho: o Digo e a pipa ficam livres para a campanha (sem mandar o Digo para a praça).</summary>\n"
     "        public void SairDoConvite()\n        {\n            fase = Fase.Livre;\n            hud.Dica(\"\");\n            if (digo != null) digo.travaAnim = false;\n        }\n\n"
     "        public void PerguntarTutorialAposPrologo()\n        {"),
    ('''            FalarDigo(() => dialogo.Perguntar("Digo", "Quer que eu te mostre as paradas de novo, ou tu prefere sair andando por aí?",
                    "Me mostra (tutorial)", ComecarIrArena, "Vou explorar sozinho", PularMissoes),''',
     '''            // 15/10/2026: "Bora" começa o Capítulo 1 (ele ensina andar, conversar, interagir e recuperar pipa — o tutorial único da
            // Bíblia); "explorar" deixa o capítulo esperando na calçada da casa do Digo
            FalarDigo(() => dialogo.Perguntar("Digo", "Quer que eu te mostre as paradas de novo, ou tu prefere sair andando por aí?",
                    "Bora, me mostra", () => { SairDoConvite(); if (aoComecarCampanha != null) aoComecarCampanha(); else ComecarIrArena(); }, "Vou explorar sozinho", PularMissoes),'''),
])
edit(os.path.join('Demo', 'Dialogo.cs'), [
    ("            var go = GameObject.Find(quem);\n            return go != null && go.activeInHierarchy ? go.transform : null;",
     "            var go = GameObject.Find(quem);\n            if (go == null) go = GameObject.Find(\"Empinador_\" + quem);   // crianças com nome (Marreco etc.)\n            return go != null && go.activeInHierarchy ? go.transform : null;"),
])

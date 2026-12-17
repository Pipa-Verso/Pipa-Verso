# 16/10/2026 — instala a Cutscene 1 do Prólogo (vídeo do Flow + narração aprovada pelo Eduardo).
# Só rodar com o Unity FORA do Play. Faz backup em Backups/*.antes-cutscene1-2026-10-16.
import os, shutil
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
SCR = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Scripts")
RES = os.path.join(RAIZ, r"PipaVerse-Unity63\Assets\PipaVerse\Resources\Cutscenes")
BK = os.path.join(RAIZ, "Backups")
VIDEO = r"D:\Pipa Verse\Cut Scene\Cutscene 1.mp4"
AQUI = os.path.dirname(os.path.abspath(__file__))

def trocar(nome, pares):
    p = os.path.join(SCR, nome)
    s = open(p, encoding="utf-8").read()
    bk = os.path.join(BK, nome + ".antes-cutscene1-2026-10-16")
    if not os.path.exists(bk): shutil.copy2(p, bk)
    for a, b in pares:
        if b in s: continue
        assert s.count(a) == 1, (nome, a)
        s = s.replace(a, b)
    open(p, "w", encoding="utf-8").write(s)
    print("ok", nome)

trocar("JogoDemo.cs", [
    ("menu.aoComecar = () => ComCarregamento(IniciarPrologo);",
     "menu.aoComecar = () => JogoNovoComCutscene(IniciarPrologo);   // 16/10: Cutscene 1 (O Adulto) antes do carregamento"),
    ("if (irDiretoParaCriacao) { irDiretoParaCriacao = false; ComCarregamento(IniciarPrologo); }",
     "if (irDiretoParaCriacao) { irDiretoParaCriacao = false; JogoNovoComCutscene(IniciarPrologo); }"),
])
trocar("JogoPrologo.cs", [
    ('N("Fim de tarde. Notificações, compromissos, barulho."),',
     'N("O barulho some. Sem saber como, você está no seu quarto."),   // 16/10: o escritório agora é a Cutscene 1'),
])
shutil.copy2(os.path.join(AQUI, "JogoCutscene.cs.txt"), os.path.join(SCR, "JogoCutscene.cs"))
os.makedirs(RES, exist_ok=True)
shutil.copy2(VIDEO, os.path.join(RES, "Cutscene1.mp4"))
print("ok JogoCutscene.cs + Resources/Cutscenes/Cutscene1.mp4")

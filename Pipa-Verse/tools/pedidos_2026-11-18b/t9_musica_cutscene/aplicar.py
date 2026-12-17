# T9 (18/11/2026): música na Cutscene 1 — copia MusicaCutscene.cs + música para Assets e faz 3 edições pontuais no JogoCutscene.cs.
# Rodar com tools/.trava_codigo e tools/.trava_unity (editor fora do Play). Idempotente.
import os, shutil, sys
RAIZ = r"D:/Pipa Verse/Pipa-Verse"
NOVO = os.path.join(RAIZ, "tools/pedidos_2026-11-18b/t9_musica_cutscene/novo")
SCR = os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Scripts")
RES = os.path.join(RAIZ, "PipaVerse-Unity63/Assets/PipaVerse/Resources/Musica")
os.makedirs(RES, exist_ok=True)
for f in ("MusicaCutscene.cs", "MusicaCutscene.cs.meta"):
    shutil.copy2(os.path.join(NOVO, f), os.path.join(SCR, "Audio", f))
for f in ("Cutscene_BossaNova.ogg", "Cutscene_BossaNova.ogg.meta"):
    shutil.copy2(os.path.join(NOVO, f), os.path.join(RES, f))

alvo = os.path.join(SCR, "JogoCutscene.cs")
s = open(alvo, encoding="utf-8", newline="").read()   # o arquivo mistura LF e CRLF: preservar como está
trocas = [
    ("            fonte.playOnAwake = false; fonte.spatialBlend = 0f;\n            var vp = go.AddComponent<VideoPlayer>();",
     "            fonte.playOnAwake = false; fonte.spatialBlend = 0f;\n"
     "            PipaVerse.Audio.MusicaCutscene.Proteger(fonte);   // 18/11 (T9): o som do vídeo não abaixa junto com o jogo\n"
     "            var vp = go.AddComponent<VideoPlayer>();"),
    ("            if (vp.isPrepared) vp.Play();\n",
     "            if (vp.isPrepared) vp.Play();\n"
     "            // 18/11/2026 (T9, Eduardo: música divertida em vez dos barulhos do jogo): bossa nova CC0 com fade e o jogo quase mudo\n"
     "            PipaVerse.Audio.MusicaCutscene.Iniciar(volume: 0.35f, dono: go);\n"),
    ("            // some num fade para o preto e segue para o carregamento (que cobre a tela por baixo)\n",
     "            // some num fade para o preto e segue para o carregamento (que cobre a tela por baixo)\n"
     "            PipaVerse.Audio.MusicaCutscene.Parar(1.0f);   // 18/11 (T9): música sai com fade e os sons do jogo voltam\n"),
]
n = 0
for a, b in trocas:
    if b in s: continue
    if s.count(a) != 1: sys.exit(f"trecho não achado (ou repetido): {a[:60]!r}")
    s = s.replace(a, b); n += 1
open(alvo, "w", encoding="utf-8", newline="").write(s)
print(f"ok: {n} edições aplicadas em JogoCutscene.cs; MusicaCutscene.cs e Resources/Musica/Cutscene_BossaNova.ogg copiados")

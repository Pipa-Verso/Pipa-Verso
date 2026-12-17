# 17/10/2026: aplica a missão 2.4 "Corre!" no projeto Unity (rodar SÓ com o Unity fora do Play: conferir so_play antes).
# Copia JogoCapitulo2Corre.cs e CameraClose.cs para Assets, registra os eventos, põe Pipa.Ancora, o ponto "pracinha_voo",
# o roteiro da 2.4 no cap02.json e as montagens novas (cabresto deitado) em Resources/PipaRealista.
import json, os, shutil
RAIZ = "D:/Pipa Verse/Pipa-Verse"
ESP = RAIZ + "/tools/historia/cap2/missao/espera"
S = RAIZ + "/PipaVerse-Unity63/Assets/PipaVerse/Scripts"
R = RAIZ + "/PipaVerse-Unity63/Assets/PipaVerse/Resources"

def edit(p, a, b):
    s = open(p, encoding="utf-8").read()
    if b in s: return
    assert s.count(a) == 1, (p, a)
    open(p, "w", encoding="utf-8").write(s.replace(a, b))

for f in ("JogoCapitulo2Corre.cs", "CameraClose.cs"): shutil.copy(f"{ESP}/{f}", f"{S}/{f}")
edit(f"{S}/JogoCapitulo2.cs", "            RegistrarEventosAssinatura();   // missão 2.3 (JogoCapitulo2Assinatura.cs)",
     "            RegistrarEventosAssinatura();   // missão 2.3 (JogoCapitulo2Assinatura.cs)\n            RegistrarEventosCorre();        // missão 2.4 (JogoCapitulo2Corre.cs)")
edit(f"{S}/Pipa.cs", "        public float AlturaAcimaDaMao() => position.y - anchor.y;",
     "        public float AlturaAcimaDaMao() => position.y - anchor.y;\n        /// <summary>Onde a linha está presa (mão de quem empina).</summary>\n        public Vector3 Ancora => anchor;")

p = f"{R}/Historia/pontos.json"; d = json.load(open(p, encoding="utf-8"))
d["pracinha_voo"] = [-24.0, 6.03, -24.0]
json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=2)

p = f"{R}/Historia/capitulos/cap02.json"; d = json.load(open(p, encoding="utf-8"))
d["_emConstrucao"] = "Missão 2.5, resenha e gancho ainda não feitos: o capítulo não pode terminar (nem dar o nível 2) antes da 2.5. Tirar quando a 2.5 entrar."
d["_fonte"] = d["_fonte"].replace("(roteiros da 2.1, 2.2 e 2.3)", "(roteiros da 2.1 a 2.4)")
d["missoes"] = [m for m in d["missoes"] if m["id"] != "2.4"]
F = lambda *falas: {"tipo": "falar", "_nota": "proposta", "falas": [list(x) for x in falas]}
d["missoes"].append({"id": "2.4", "titulo": "Corre!",
  "_bíblia": "O primeiro voo falha. Digo corre, tropeça e culpa o vento. Bia ajusta o cabresto, mas obriga o jogador a entender o problema. Na terceira tentativa, a pipa permanece no ar. A interface desaparece por alguns segundos. Digo fica em silêncio, raro para ele. “Aí. Agora voltou.”",
  "passos": [
    F(("Digo", "Bora estrear! Na Pracinha o vento é bom.")),
    {"tipo": "evento", "nome": "ir_pracinha"},
    {"tipo": "evento", "nome": "tentativa1"},
    F(("Digo", "Foi o vento! O vento virou do nada!"), ("Bia", "Vento nada. Olha como ela rodou.")),
    {"tipo": "evento", "nome": "pergunta_cabresto"},
    F(("Bia", "Isso. O nó tá muito pra frente, ela não pega o vento.")),
    {"tipo": "evento", "nome": "ajuste_cabresto"},
    F(("Bia", "Lembra? Eu disse que depois a gente via.")),
    {"tipo": "evento", "nome": "tentativa2"},
    F(("Bia", "Agora o cabresto tá certo. Na calmaria tem que recolher linha, não esperar.")),
    {"tipo": "evento", "nome": "tentativa3"},
    {"tipo": "falar", "_nota": "Bíblia (ao pé da letra)", "falas": [["Digo", "Aí. Agora voltou."]]},
    {"tipo": "gravar", "chave": "cap2_primeiro_voo", "valor": "feito"}]})
json.dump(d, open(p, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
shutil.copy(p, RAIZ + "/tools/historia/cap2/missao/cap02.json")

for f in os.listdir(RAIZ + "/cenarios/pipa_realista/export"):
    if f.endswith("_Montagem.glb"): shutil.copy(RAIZ + "/cenarios/pipa_realista/export/" + f, R + "/PipaRealista/" + f)
print("2.4 aplicada:", [m["id"] for m in d["missoes"]])

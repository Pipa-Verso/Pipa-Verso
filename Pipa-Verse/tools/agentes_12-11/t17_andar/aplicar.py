# t17 (12/11/2026): edições mínimas e pontuais das velocidades a pé (andar = metade do correr antigo; correr +19 %).
# Uso: python aplicar.py [desfazer]. Cada troca confere que o texto antigo existe UMA vez (senão não grava nada).
import sys, io
A = "D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/"
T = [
 (A + "Scripts/Jogador.cs",
  "        // velocidades próximas às de uma pessoa (o passo das animações acompanha)\n        public float andar = 2.0f, correr = 5.2f, pulo = 6.5f, gravidade = 22f;",
  "        // velocidades próximas às de uma pessoa (o passo das animações acompanha)\n"
  "        // 12/11/2026 (Eduardo, vídeo \"Andar devagar\": \"o andar ser metade dessa velocidade que ele está correndo atualmente\" e o correr\n"
  "        // \"um pouco mais rápido\"): andar 2,0 → 2,6 (metade do correr antigo de 5,2) e correr 5,2 → 6,2 (+19 %). Valem no quarto; na cidade\n"
  "        // quem escreve aqui a cada quadro é o GTA4.AplicadorMovimento (ParametrosMovimento, os mesmos números).\n"
  "        public float andar = 2.6f, correr = 6.2f, pulo = 6.5f, gravidade = 22f;\n"
  "        /// <summary>12/11/2026: velocidade (m/s) em que os ciclos aprovados \"andar\"/\"correr\" (Resources/AnimacoesJogadorGenies) foram\n"
  "        /// gravados — passada a 1×, medida no Play com o pé parado no apoio (tools/agentes_12-11/t17_andar). A animação toca a\n"
  "        /// speed / esta (antes usava andar/correr: mudar a velocidade do jogador fazia o pé patinar).</summary>\n"
  "        public const float VEL_CLIPE_ANDAR = 2.0f, VEL_CLIPE_CORRER = 5.2f;"),
 (A + "Scripts/Jogador.cs",
  "                float natural = m.VelocidadeNatural(a) ?? (a == \"andar\" ? andar : correr);",
  "                float natural = m.VelocidadeNatural(a) ?? (a == \"andar\" ? VEL_CLIPE_ANDAR : VEL_CLIPE_CORRER);   // 12/11 (t17): passada do clipe, não a velocidade pedida"),
 (A + "Scripts/GTA4/Jogador/ParametrosMovimento.cs",
  "        public float andar = 2.0f;\n        public float trotar = 3.4f;\n        public float correr = 5.2f;\n        public float sprint = 6.5f;",
  "        // 12/11/2026 (Eduardo, vídeo \"Andar devagar\"): andar = metade do correr antigo (2,0 → 2,6); correr +19 % (5,2 → 6,2);\n"
  "        // trote e sprint (desligados abaixo) na mesma proporção do correr\n"
  "        public float andar = 2.6f;\n        public float trotar = 4.1f;\n        public float correr = 6.2f;\n        public float sprint = 7.8f;"),
 # perseguições: mantêm a mesma folga em relação ao jogador (× 6,2/5,2 = 1,19): o cão ganha em reta com fôlego e perde cansado
 # (o do cão primeiro: o 5.5 novo do ladrão repetiria o texto)
 (A + "Resources/perseguicao_pipa.json", '    "velAtePipa": 5.5,\n', '    "velAtePipa": 6.55,\n'),
 (A + "Resources/perseguicao_pipa.json", '    "velFuga": 5.8,\n    "velCansado": 4.2,', '    "velFuga": 6.9,\n    "velCansado": 5.0,'),
 (A + "Resources/perseguicao_pipa.json", '    "velAtePipa": 4.6,', '    "velAtePipa": 5.5,'),
 (A + "Resources/perseguicao_pipa.json", '    "velFuga": 4.9,\n    "velCansado": 3.6,', '    "velFuga": 5.85,\n    "velCansado": 4.3,'),
 (A + "Scripts/Demo/Cachorro.cs",
  '        [Tooltip("Galope com fôlego (m/s). O jogador corre a 5,2 m/s (Jogador.correr): o cão ganha em reta enquanto tem fôlego.")]\n        public float velFuga = 5.8f;',
  '        [Tooltip("Galope com fôlego (m/s). O jogador corre a 6,2 m/s (Jogador.correr, 12/11/2026): o cão ganha em reta enquanto tem fôlego.")]\n        public float velFuga = 6.9f;'),
 (A + "Scripts/Demo/Cachorro.cs", '        public float velCansado = 4.2f;', '        public float velCansado = 5.0f;'),
 (A + "Scripts/Demo/Cachorro.cs", 'Mathf.Clamp(vel / VEL_CORRER_CLIPE, 0.8f, 3.8f));', 'Mathf.Clamp(vel / VEL_CORRER_CLIPE, 0.8f, 4.4f));   // 12/11 (t17): até 7 m/s sem patinar (fuga 6,9)'),
]

def main():
    desfazer = len(sys.argv) > 1 and sys.argv[1] == "desfazer"
    arqs = {}
    testar = len(sys.argv) > 1 and sys.argv[1] == "testar"
    for f, velho, novo in (reversed(T) if desfazer else T):
        if desfazer: velho, novo = novo, velho
        s = arqs.get(f) or io.open(f, encoding="utf-8", newline="").read()
        crlf = "\r\n" in s
        v = velho.replace("\n", "\r\n") if crlf else velho
        n = novo.replace("\n", "\r\n") if crlf else novo
        c = s.count(v)
        if c != 1: print("ERRO", f, "ocorrencias", c); sys.exit(1)
        arqs[f] = s.replace(v, n)
    if testar: print("ok: todas as trocas acham o texto 1 vez"); return
    for f, s in arqs.items():
        io.open(f, "w", encoding="utf-8", newline="").write(s)
        print("gravado", f)

main()

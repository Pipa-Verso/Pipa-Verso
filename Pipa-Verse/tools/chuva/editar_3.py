# Chuva etapa 3: ChuvaClima cria ChuvaChao + ChuvaPocas; ConfigChuva ganha os números do chão molhado e das poças.
import os
os.chdir(r"D:/Pipa Verse/Pipa-Verse/tools/chuva/espera7")

def edit(p, pares):
    s = open(p, encoding='utf-8').read()
    for a, b in pares:
        assert a in s, (p, a[:80])
        s = s.replace(a, b, 1)
    open(p, 'w', encoding='utf-8', newline='').write(s)

edit('Scripts/GTA4/Mundo/ChuvaClima.cs', [
("""            if (GetComponent<RelampagoClima>() == null) gameObject.AddComponent<RelampagoClima>();""",
"""            if (GetComponent<RelampagoClima>() == null) gameObject.AddComponent<RelampagoClima>();
            if (GetComponent<ChuvaChao>() == null) gameObject.AddComponent<ChuvaChao>();               // etapa 3
            if (GetComponent<ChuvaPocas>() == null) gameObject.AddComponent<ChuvaPocas>();"""),
])

edit('Scripts/GTA4/Mundo/ConfigChuva.cs', [
("""        static ConfigChuva padrao;""", """        [Header("Chão molhado (etapa 3)")]
        [Tooltip("Segundos reais de chuva cheia até o chão ficar todo molhado (garoa demora ~3× mais).")]
        public float tempoMolhar = 45f;
        [Tooltip("Segundos reais para secar de todo depois que a chuva para.")]
        public float tempoSecar = 240f;
        [Tooltip("Quanto o asfalto escurece molhado (0–1) e o brilho (smoothness) que ele chega.")]
        [Range(0, 1)] public float escurecerAsfalto = 0.35f;
        [Range(0, 1)] public float brilhoAsfalto = 0.58f;
        [Tooltip("Calçada, piso, concreto, faixa: escurecer e brilho.")]
        [Range(0, 1)] public float escurecerCalcada = 0.22f;
        [Range(0, 1)] public float brilhoCalcada = 0.48f;
        [Tooltip("Telhado e laje: brilho molhado.")]
        [Range(0, 1)] public float brilhoTelhado = 0.42f;

        [Header("Poças (etapa 3)")]
        public int pocasMax = 40;
        [Tooltip("Raio em volta da câmera onde aparecem poças (m).")]
        public float raioPocas = 30f;
        [Tooltip("Tamanho da célula de sorteio (m): no máximo uma poça por célula.")]
        public float celulaPoca = 6f;
        [Tooltip("Chance de uma célula com piso de rua/calçada plano e a céu aberto ter poça.")]
        [Range(0, 1)] public float chancePoca = 0.35f;
        [Tooltip("Diâmetro da poça (m), mín.–máx.")]
        public Vector2 tamanhoPoca = new Vector2(0.9f, 2.8f);

        static ConfigChuva padrao;"""),
])

a = 'Resources/Clima/ConfigChuva.asset'
t = open(a, encoding='utf-8').read().rstrip('\n') + """
  tempoMolhar: 45
  tempoSecar: 240
  escurecerAsfalto: 0.35
  brilhoAsfalto: 0.58
  escurecerCalcada: 0.22
  brilhoCalcada: 0.48
  brilhoTelhado: 0.42
  pocasMax: 40
  raioPocas: 30
  celulaPoca: 6
  chancePoca: 0.35
  tamanhoPoca: {x: 0.9, y: 2.8}
"""
open(a, 'w', encoding='utf-8', newline='\n').write(t)
print('ok')

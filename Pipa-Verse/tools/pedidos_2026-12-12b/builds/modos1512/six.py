from pathlib import Path
import shutil,os,sys,statistics
d=Path(__file__).resolve().parent
root=d.parents[3]
os.chdir(root)
web=root.parent/'PipaVerse-Web'
src=root/'PipaVerse-Unity63/Assets/PipaVerse/Scripts'
dest=web/'Assets/PipaVerse/Scripts'
bak=d/'antes6'
pairs={}
def edit(rel,*changes):
 p=src/rel
 q=dest/rel
 b=bak/rel
 b.parent.mkdir(exist_ok=True,parents=True)
 if not b.exists():
  assert p.read_text('utf-8-sig')==q.read_text('utf-8-sig'),rel
  shutil.copy2(p,b)
 s=b.read_text('utf-8-sig')
 for a,c in changes:
  assert s.count(a)==1,(rel,a)
  s=s.replace(a,c)
 for f in [p,q]:
  buf=f.read_bytes()
  data=(s.replace('\n','\r\n') if b'\r\n' in buf else s).encode('utf-8-sig' if buf.startswith(b'\xef\xbb\xbf') else 'utf8')
  assert f.read_text('utf-8-sig') in [s,b.read_text('utf-8-sig')],rel
  pairs[f]=data
edit('Mundo/StreamingSetores.cs',
('public static float Anel => celulaM;', '''public static float Anel => celulaM;
        // Não alterar a grade de coordenadas. A câmera, a previsão de movimento
        // e os pinos continuam solicitando cenários além deste raio.
        public static float RaioDetalhe => OrcamentoVideo.AndroidLeve ? Mathf.Min(Anel, 25f) : Anel;
        static float Retencao => OrcamentoVideo.AndroidLeve ? 2f : SEGURA_S;'''),
 ('DistCaixa(b, fr)) < Anel;', 'DistCaixa(b, fr)) < RaioDetalhe;'),
 ('anel = Anel;', 'anel = RaioDetalhe;'),
 ('agora - precisouEm[i] > SEGURA_S','agora - precisouEm[i] > Retencao'),
 ('minimo ? 6 : 20','OrcamentoVideo.AndroidLeve ? 2 : minimo ? 6 : 20'),
 ('minimo ? 20f : 45f','OrcamentoVideo.AndroidLeve ? 8f : minimo ? 20f : 45f'))
for p in list(pairs):
 assert pairs[p].count(b'agora - precisouEm <= SEGURA_S')==3
 pairs[p]=pairs[p].replace(b'agora - precisouEm <= SEGURA_S',b'agora - precisouEm <= Retencao')
edit('Mundo/HorizonteSilhuetas.cs', ('StreamingSetores.SemLonge ? StreamingSetores.Anel :','StreamingSetores.SemLonge ? StreamingSetores.RaioDetalhe :'))
edit('Mundo/CenasSetores.cs',('cargasEmAndamento >= MAX_CARGAS','cargasEmAndamento >= (OrcamentoVideo.AndroidLeve ? 1 : MAX_CARGAS)'))
edit('Avatar/NpcsGenies.cs',
 ('        void Start()\n        {','''        void Start()
        {
            if (PipaVerse.Mundo.OrcamentoVideo.AndroidLeve) simultaneos = 1;'''),
 ('VagasDestino => PipaVerse.Mundo.OrcamentoVideo.Minimo','VagasDestino => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 1 : PipaVerse.Mundo.OrcamentoVideo.Minimo'),
 ('VagasDestinoEmp => PipaVerse.Mundo.OrcamentoVideo.Minimo','VagasDestinoEmp => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 1 : PipaVerse.Mundo.OrcamentoVideo.Minimo'),
 ('public const float HISTERESE_M = 30f;', '''public const float HISTERESE_M = 30f;
        static float MargemVisual => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 11f : HISTERESE_M;
        static float EsperaVisual => PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 2f : ESPERA_DESMONTAR_S;'''),
 ('float sai = raio + HISTERESE_M','float sai = raio + MargemVisual'),
 ('float sai = RaioEmpinadores + HISTERESE_M','float sai = RaioEmpinadores + MargemVisual'),
 ('(tela ? raio + HISTERESE_M : raio)','(tela ? raio + MargemVisual : raio)'))
for p in list(pairs):
 if p.name=='NpcsGenies.cs':pairs[p]=pairs[p].replace(b'agora - t0 < ESPERA_DESMONTAR_S',b'agora - t0 < EsperaVisual')
edit('Mundo/LodPersonagens.cs',
 ('public bool meu, digo, fora;', 'public bool meu, digo, fora, distante;'),
 ('                an.acc += dt;', '''                an.acc += dt;
                // Fora da distância de desenho, só atualiza a pose em intervalos.
                // A lógica dos NPCs e o relógio da animação continuam independentes.
                if (an.distante && an.acc < DT_MAX_PARADO && !an.fixo && cam != null &&
                    (an.a.transform.position - cam.transform.position).sqrMagnitude > 45f * 45f) continue;'''),
 ('                bool desloca = Deslocando(an, p, out float vel);','''                an.distante = Mundo.OrcamentoVideo.AndroidLeve && !an.fixo && d > 45f;
                bool desloca = Deslocando(an, p, out float vel);'''))
edit('Jogo.cs',('Time.maximumDeltaTime = 0.1f;', 'Time.maximumDeltaTime = Mundo.OrcamentoVideo.AndroidLeve ? FIXED_DT * MAX_STEPS : 0.1f;'))
edit('Trafego/TrafegoCidade.cs',('Quantidade = Mathf.Min(Quantidade, 12); alvoPerto = Mathf.Min(alvoPerto, 8);','Quantidade = Mathf.Min(Quantidade, PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 4 : 12); alvoPerto = Mathf.Min(alvoPerto, PipaVerse.Mundo.OrcamentoVideo.AndroidLeve ? 3 : 8);'))
for f,b in pairs.items():f.write_bytes(b)
print(len(pairs)//2)

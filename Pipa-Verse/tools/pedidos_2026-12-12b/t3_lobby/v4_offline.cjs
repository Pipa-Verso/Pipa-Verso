'use strict';
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const assert = require('node:assert/strict');
const root = path.resolve(__dirname, '../../..');
const mod = path.join(root, 'tools/online/servidor/modulo');
const ts = require(path.join(mod, 'node_modules/typescript'));
const src = name => fs.readFileSync(path.join(mod, 'src', name + '.ts'), 'utf8');
const client = fs.readFileSync(path.join(root,
    'PipaVerse-Unity63/Assets/PipaVerse/Scripts/Online/Unity/GrupoOnline.cs'), 'utf8');
const calls = [...client.matchAll(/Chamar\("([a-z_]+)"/g)].map(m => m[1]);
const routes = new Map([...src('main').matchAll(/registerRpc\("([a-z_]+)",\s*(\w+)\)/g)]
    .map(m => [m[1], m[2]]));
const js = ts.transpileModule(['config','util','servidor','lobby'].map(src).join('\n'),
    { compilerOptions: {target: ts.ScriptTarget.ES5} }).outputText;
let now, db, seq;
const profile = id => ({faixa:id==='K'?'ate8':'18mais'});
const ctx = vm.createContext({
    Date: {now: () => now}, SISTEMA: 'system', COL_JOGADOR: 'jogador',
    travaBeta() {}, garantirConta: (_,__,id) => profile(id), lerPerfil: (_,id) => profile(id), bloqueioDeEntrada: () => ''
});
vm.runInContext(js, ctx);
const key = r => JSON.stringify([r.userId,r.collection,r.key]);
const user = userId => ({userId, displayName:userId, username:userId});
const nk = {
    storageList: (owner,col,limit,cursor) => {
        const all=[...db.values()].filter(r=>r.userId===owner && r.collection===col);
        const i=Number(cursor || 0), end=i+Math.min(2,limit);
        return {objects:structuredClone(all.slice(i,end)),cursor:end<all.length?String(end):undefined};
    },
    hmacSha256Hash: (body,key) => require('node:crypto').createHmac('sha256',key).update(body).digest(),
    base16Encode: bytes => bytes.toString('hex'),
    storageRead: rows => structuredClone(rows.map(r => db.get(key(r))).filter(Boolean)),
    storageDelete: rows => rows.forEach(r => db.delete(key(r))),
    storageWrite(rows) {
        for (const r of rows) {
            const prev = db.get(key(r));
            if (r.version === '*' ? prev : r.version && r.version !== prev?.version)
                throw Error('conflict');
        }
        for (const r of rows) db.set(key(r), structuredClone({...r,version:String(++seq)}));
    },
    usersGetId: ids => ids.map(user),
    friendsList: () => ({friends:['B','C','D','E','K'].map(id => ({user:user(id),state:0}))}),
    uuidv4: () => (++seq).toString(16).padStart(8,'0') + '-0000-4000-8000-000000000000'
};
function rpc(name, userId='A', data={}) {
    assert.ok(calls.includes(name));
    return JSON.parse(ctx[routes.get(name)]({userId}, {}, nk, JSON.stringify(data)));
}
const reject = (fn,code) => assert.throws(fn, e => e.code === code);
const online = id => rpc('lobby_presenca',id,{onde:'lobby'});
const invite = amigo => rpc('grupo_convidar','A',{amigo});
const accept = () => rpc('grupo_responder','B',{dono:'A', aceitar:true});
const enter = (modo,pedidoId,id='A',codigo='') => rpc('sala_entrar',id,{modo,pedidoId,codigo});
function pair() { online('B'); invite('B'); accept(); }
let total=0, failed=0;
function test(label,fn) {
    db=new Map(); now=1800000000000; seq=0; total++;
    try { fn(); console.log('OK',label); }
    catch(e) { failed++; console.log('FALHA',label,e.code || e.name, e.stack?.match(/v4_offline.cjs:\d+/)?.[0] || ''); }
}
console.log('Node',process.version,'TypeScript',ts.version);
function posicionar(id,sala) {
    nk.storageWrite([{collection:'jogador',key:'avatar',userId:id,value:{em:1,ficha:'{}'}}]);
    return rpc('lobby_presenca',id,{onde:'mundo',salaId:sala.id,posicao:[10,1,20,90]}).outros;
}
test('privada por código compartilha presença sem grupo e encerra na saída',()=>{
    const s=enter('privada','a').sala;
    enter('privada','b','B',s.codigo);
    posicionar('A',s);
    assert.equal(posicionar('B',s)[0].id,'A');
    assert.equal(posicionar('A',s)[0].id,'B');
    rpc('sala_sair','B');
    assert.equal(posicionar('A',s).length,0);
});
test('privada por código preserva faixa e não expõe posição antiga',()=>{
    const s=enter('privada','a').sala;
    for(const id of ['K','B']) enter('privada',id,id,s.codigo);
    posicionar('A',s);
    assert.equal(posicionar('K',s).length,0);
    assert.equal(posicionar('B',s).length,1);
    now+=3001;
    assert.equal(posicionar('A',s).length,0);
});
test('casual sem grupo não compartilha posição',()=>{
    const s=enter('casual','a').sala;
    assert.equal(enter('casual','b','B').sala.id,s.id);
    posicionar('A',s);
    assert.equal(posicionar('B',s).length,0);
});
test('GrupoOnline -> main.ts -> handlers ('+calls.length+' RPCs)',()=>{
    assert.equal(new Set(calls).size,14); assert.ok(calls.includes("cidade_entrar"));
    for(const name of calls) assert.equal(typeof ctx[routes.get(name)],'function');
});
test('sem sessão',()=>reject(()=>rpc('grupo_estado',''),16));
test('não amigo online',()=>{online('X'); reject(()=>invite('X'),7);});
test('presença expira em 60 s',()=>{online('B'); now+=60000; reject(()=>invite('B'),9);});
test('convite duplicado preserva prazo',()=>{
    online('B'); const first=invite('B'); now+=1000;
    assert.deepEqual(invite('B').pendentes,first.pendentes);
});
test('convite vencido',()=>{online('B'); invite('B'); now+=60001; reject(accept,5);});
test('limite inclui pendentes',()=>{
    for(const id of ['B','C','D','E']) online(id);
    for(const id of ['B','C','D']) invite(id);
    reject(()=>invite('E'),9);
});
test('somente líder convida',()=>{pair(); online('C'); reject(()=>rpc('grupo_convidar','B',{amigo:'C'}),7);});
test('saída do líder dissolve grupo',()=>{
    pair(); assert.equal(rpc('grupo_estado','B').membros.length,2);
    rpc('grupo_sair'); assert.equal(rpc('grupo_estado','B').dono,'B');
});
test('casual mantém grupo na mesma sala',()=>{
    pair(); const a=enter('casual','p1'); assert.equal(a.membros.length,2);
    assert.ok(a.sala.id); assert.equal(enter('casual','p2','B').sala.id,a.sala.id);
});
test('treino individual em grupo',()=>{pair(); assert.deepEqual(enter('treino','p1').membros,['A']);});
test('privada repetida não grava novamente',()=>{
    const a=enter('privada','p1'), writes=seq;
    assert.match(a.sala.codigo,/^PV\d{4}$/); assert.deepEqual(enter('privada','p1'),a); assert.equal(seq,writes);
});
test('código normalizado e validade de duas horas',()=>{
    const a=enter('privada','p1').sala;
    assert.equal(enter('privada','p2','B',' '+a.codigo.toLowerCase()).sala.id,a.id);
    now+=7200000; reject(()=>enter('privada','p3','C',a.codigo),5);
});
test('modo desconhecido',()=>reject(()=>enter('outro','p1'),3));
// Autorização de servidor com valor sintético. Sem transporte ou configuração externa.
const env={SEGREDO_CIDADE:'x'.repeat(32)};
function status(cidade,salaId,jogadores=0,faixa='18mais',userId) {
    const data={cidade,salaId,jogadores,faixa,endereco:cidade+'.invalid',porta:7000,segredo:env.SEGREDO_CIDADE};
    return ctx[routes.get('servidor_cidade_status')]({env,userId},{},nk,JSON.stringify(data));
}
function city(userId='A',salaId) {
    return JSON.parse(ctx[routes.get('cidade_entrar')]({userId,env},{},nk,JSON.stringify({salaId})));
}
test('legado pagina e escolhe a mais cheia da faixa com vaga',()=>{
    status('adulto',undefined,2); status('infantil',undefined,20,'ate8');
    status('cheia',undefined,24); status('outra',undefined,9);
    assert.equal(city().endereco,'outra.invalid'); assert.equal(city('K').endereco,'infantil.invalid');
});
test('status exclusivo e restrito ao servidor',()=>{
    reject(()=>status('um','publica:01',0,'18mais','A'),7);
    reject(()=>status('um','publica:51'),3);
    status('um','publica:01'); status('um','publica:01',2);
    reject(()=>status('um','privada:PV0123'),9); reject(()=>status('um'),9);
    reject(()=>status('dois','publica:01'),9); reject(()=>status('um','publica:01',0,'ate8'),9);
});
test('casual reserva o grupo onde cabe e mantém destino após mudança de carga',()=>{
    pair(); status('lotada','publica:01',23); status('livre','publica:07',5);
    status('kids','publica:09',20,'ate8'); status('antiga',undefined,22);
    const reserva=enter('casual','p'); assert.equal(reserva.cidade,'livre'); const id=reserva.sala.id; assert.equal(id,'publica:07');
    status('lotada','publica:01',18);
    for(const u of ['A','B']) {
        const r=city(u,id);
        assert.equal(r.endereco,'livre.invalid'); assert.equal(r.porta,7000);
        const body=[u,'livre','18mais',Math.floor(now/1000)+60].join('|');
        assert.equal(r.bilhete,body+'|'+nk.base16Encode(nk.hmacSha256Hash(body,env.SEGREDO_CIDADE)));
    }
    reject(()=>city('A','publica:01'),9);
});
test('sem capacidade para todos permanece no lobby',()=>{
    pair(); status('unica','publica:01',23); reject(()=>enter('casual','p'),14);
    assert.equal(rpc('grupo_estado').sala,null);
});
test('reserva sem instância, cheia ou silenciosa nunca usa legado',()=>{
    status('antiga'); const id=enter('casual','p').sala.id;
    reject(()=>city(),14); status('nova',id,24); reject(()=>city(),14);
    status('nova',id); now+=31000; status('antiga'); reject(()=>city(),14);
    status('nova',id); assert.equal(city().endereco,'nova.invalid');
});
test('privada exige reserva e faixa, inclusive quando o id é conhecido',()=>{
    const s=enter('privada','p').sala; status('dedicada',s.id);
    reject(()=>city('B',s.id),9); reject(()=>city('B'),14);
    enter('privada','p2','B',s.codigo); assert.equal(city('B').endereco,city().endereco);
    reject(()=>enter('privada','p3','K',s.codigo),9); reject(()=>city('K'),14);
    rpc('sala_sair','B'); reject(()=>city('B',s.id),9); reject(()=>city('B'),14);
});
test('treino não expõe cidade a outro jogador nem ao próprio grupo',()=>{
    pair(); const id=enter('treino','p').sala.id; status('solo',id);
    assert.equal(city().endereco,'solo.invalid'); reject(()=>city('B'),14);
    reject(()=>city('B',id),9); status('solo',id,1); reject(()=>city(),14);
    status('legado'); assert.equal(city('B').endereco,'legado.invalid');
});
test('presença renova reserva viva, sem ressuscitar a vencida',()=>{
    const id=enter('treino','p').sala.id;
    now+=800000; rpc('lobby_presenca','A',{onde:'mundo'});
    now+=200000; status('solo',id); assert.equal(city().endereco,'solo.invalid');
    now+=700000; rpc('lobby_presenca','A',{onde:'mundo'}); status('solo',id);
    reject(()=>city(),9);
});
test('privada vencida mesmo com reserva renovada',()=>{
    const id=enter('privada','p').sala.id;
    for(let i=0;i<11;i++){now+=600000; rpc('lobby_presenca','A',{onde:'mundo'});}
    now+=600000; status('priv',id); reject(()=>city(),9);
});
test('troca de modo invalida o destino anterior',()=>{
    const a=enter('privada','p').sala.id; status('priv',a);
    const b=enter('treino','p2').sala.id; status('solo',b);
    reject(()=>city('A',a),9); assert.equal(city('A',b).endereco,'solo.invalid');
});
test('cidade do grupo silenciosa não redireciona o grupo para outra',()=>{
    pair(); status('original','publica:02');
    const id=enter('casual','p').sala.id;
    now+=31000; status('outra','publica:03');
    reject(()=>enter('casual','p2','B'),14);
    assert.equal(rpc('grupo_estado').sala.id,id);
    status('original',id); assert.equal(city('B',id).endereco,'original.invalid');
});
test('privada cheia conserva a reserva anterior do convidado',()=>{
    const s=enter('privada','p').sala; status('priv',s.id,24);
    const solo=enter('treino','p2','B').sala; status('solo',solo.id);
    reject(()=>enter('privada','p3','B',s.codigo),9);
    assert.equal(city('B',solo.id).endereco,'solo.invalid');
});
test('instância registrada depois da reserva ainda valida a faixa',()=>{
    const s=enter('privada','p').sala; status('kids',s.id,0,'ate8'); status('legado');
    reject(()=>city('A',s.id),14);
});
test('grupo de faixas diferentes não se divide entre duas cidades',()=>{
    online('K'); invite('K'); rpc('grupo_responder','K',{dono:'A',aceitar:true});
    status('adulto','publica:01'); status('kids','publica:02',0,'ate8');
    reject(()=>enter('casual','p'),9); assert.equal(rpc('grupo_estado').sala,null);
});
test('ao vencer a reserva antiga o grupo inteiro pode mudar de cidade',()=>{
    pair(); status('antiga','publica:01'); enter('casual','p');
    now+=900000; status('nova','publica:02');
    const s=enter('casual','p2').sala;
    assert.equal(s.id,'publica:02'); assert.equal(city('B',s.id).endereco,'nova.invalid');
});
console.log(total-failed+'/'+total,'aprovados');
process.exitCode=failed?1:0;

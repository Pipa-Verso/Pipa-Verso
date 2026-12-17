(async()=>{
const cmd=window.__TAURI__.core.invoke
const old=(await cmd('inicio')).pasta_jogo
if(old.replaceAll('\\','/').replace(/\/$/,'')!=='D:/Jogos/Pipa Verso')return 'outra pasta'
try{
await cmd('definir_pasta',{pasta:'D:\\Pipa Verse\\PipaVerse-Web\\Build\\Windows-Online1512'})
await cmd('jogar')
return 'abriu'
} catch(e){return e.codigo || 'falha'}
finally{await cmd('definir_pasta',{pasta:old})}
})()

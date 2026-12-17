# P02 (23/11): acerta na FONTE (Cenas/ReeloCity.unity, fechada no editor) só as 2 linhas m_Mesh do Skate_deck (MeshFilter &130448473 e
# MeshCollider &130448471) para a malha original Pista_skate.asset#Skate_deck. Com a trava do Unity. Cópia de antes em antes/2026-11-23_1340.
import re,sys
P='D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Cenas/ReeloCity.unity'
NOVO='m_Mesh: {fileID: -5489118152189906676, guid: 72255123e62cfd646922d5b9f187763f, type: 2}'
b=open(P,'rb').read(); t=b.decode('utf-8')
n=0
for fid,tipo in (('130448473','MeshFilter'),('130448471','MeshCollider')):
    i=t.find('&'+fid+'\n'+tipo+':'); assert i>0,(fid,tipo)
    j=t.find('\n--- ',i); doc=t[i:j]
    assert 'm_GameObject: {fileID: 130448469}' in doc
    if 'm_Mesh: {fileID: 0}' in doc:
        doc2=doc.replace('m_Mesh: {fileID: 0}',NOVO,1); t=t[:i]+doc2+t[j:]; n+=1
open(P,'wb').write(t.encode('utf-8'))
print('linhas trocadas:',n)

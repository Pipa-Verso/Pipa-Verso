import numpy as np, sys
def gravar(f,V,T):
    with open(f,'wb') as w:
        w.write(np.int32(len(V)).tobytes()); w.write(np.asarray(V,np.float32).tobytes()); w.write(np.int32(T.size).tobytes()); w.write(np.asarray(T,np.int32).tobytes())
if __name__=='__main__':
  for f in sys.argv[1:]:
    z=np.load(f); gravar(f.replace('.npz','.novo.bin'),z['V'],z['T'])

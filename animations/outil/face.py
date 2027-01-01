"""face.py sortie n:t:angle... : buste vu de face, sous un angle."""
import sys, rendu; from PIL import Image; from multiprocessing import Pool
def f(a):
    n,t,y=a.split(':'); c=rendu.load(int(n)); return rendu.draw(rendu.body(c,int(float(t)*30),rendu.things(int(n))),float(y),330,330,2,(0,1.4,.1),.8,20)
if __name__=='__main__':
    with Pool(4) as p: r=p.map(f,sys.argv[2:],1)
    o=Image.new('RGB',(1320,330*-(-len(r)//4)))
    for i,x in enumerate(r): o.paste(x,(330*(i%4),330*(i//4)))
    o.save(sys.argv[1])

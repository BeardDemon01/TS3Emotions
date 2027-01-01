import numpy as np, glob, rendu, objets
from rendu import g,pose
def frame(c,t): return pose(c,min(int(round(t*30)),c.frame_count-1))
def tab():
    V=objets.hand_mesh('Chocolate')[0]; c=rendu.load(35); m=g.b('l_hand')
    for t in (1.55,1.7,1.85,4.95,5.1,5.25):
        R,P=frame(c,t); W=P[m]+R[m].apply(V); h=(W-P[m])@R[m].apply(objets_up()); k=h>h.max()-.004; mo=(P[g.b('uplip')]+P[g.b('lolip')])/2
        print('choco %.2f bout - bouche cm'%t,((W[k].mean(0)-mo)*100).round(1),'dir',R[m].apply(objets_up()).round(2))
def objets_up():
    f0,p0=map(np.array,g.hand_axes('l')); return g.R0[g.b('l_hand')].inv().apply(-np.cross(f0,p0))
def bulle():
    V=objets.hand_mesh('Bubble')[0]; c=rendu.load(25); m=g.b('l_hand'); out=[]
    for t in np.arange(.7,6.4,1/30):
        R,P=frame(c,t); W=P[m]+R[m].apply(V); n=np.cross(W[1]-W[0],W[2]-W[0]); n/=np.linalg.norm(n); n*=np.sign(n[1]); o=W.mean(0)
        pts=[]
        for f in ('index','mid','ring','pinky','thumb'):
            j=[P[g.b('r_%s%d'%(f,i))] for i in range(3)]; pts+=j+[j[2]+.9*(j[2]-j[1])]
        pts.append(P[g.b('r_hand')]); d=[(p-o)@n*100 for p in pts]
        L=[]
        for f in ('index','mid','ring','pinky'):
            j=[P[g.b('l_%s%d'%(f,i))] for i in range(3)]; L+=j+[j[2]+.9*(j[2]-j[1])]
        out.append((min(d),max((p-o)@n*100 for p in L),t))
    a=np.array(out); from choregraphies import POP; print('par bulle',[round(a[(a[:,2]>t-.1)&(a[:,2]<t+.2),0].min(),1) for t in POP]); print('bulle : main droite min %.1f cm (a %.2f s), mediane %.1f ; doigts gauches max %.1f'%(a[:,0].min(),a[a[:,0].argmin(),2],np.median(a[:,0]),a[:,1].max()))
tab(); bulle()

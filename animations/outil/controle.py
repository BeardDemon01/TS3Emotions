import sys,numpy as np
ARG=sys.argv[1:]; sys.argv=['x']
exec(open('rendu.py').read().split("if __name__ == '__main__'")[0])
from multiprocessing import Pool
def chk(n):
    c=load(n); hit=0;hf=0;toe=[];v=0;vf=0;prev=None;bad={};twist=0;sl=0
    b=g.b; h=b('head')
    for f in range(0,c.frame_count):
        R,P=pose(c,f); W=(R[h]*g.R0[h].inv()).inv()
        for s in 'lr':
            J=[(P[b('%s_%s%d'%(s,x,1))]+P[b('%s_%s%d'%(s,x,2))])/2 for x in('index','mid','ring','pinky')]+[P[b(s+'_hand')]]+[P[b('%s_%s2'%(s,x))] for x in('index','mid','ring','pinky')]
            for q in J:
                u=W.apply(q-P[h]); d=max(.097-np.linalg.norm((u-[0,.085,-.005])),.058-np.linalg.norm(u-[0,.015,.045]),0)
                if d>hit: hit,hf=d,f
            toe.append(P[b(s+'_toe')][1]); 
            a=(R[b(s+'_forearm')].inv()*R[b(s+'_hand')]); t=(g.R0[b(s+'_forearm')].inv()*g.R0[b(s+'_hand')]).inv()*a; tw=np.degrees(t.magnitude()); bad.setdefault(s,{})[f]=tw; twist=max(twist,tw)
        if prev is not None:
            m=np.linalg.norm(P-prev,axis=1).max()*30
            if m>v: v,vf=m,f
        prev=P
    return '%2d tete %.1f cm (i%d)  orteil bas %.1f  vitesse %.1f m/s (i%d)  poignet %d deg %s'%(n,hit*100,hf,min(toe)*100,v,vf,twist,{s:sorted({round(f/30,1) for f,x in d.items() if x>140})[::2] for s,d in bad.items() if max(d.values())>140})
if __name__=='__main__':
    with Pool(4) as p:
        for l in p.imap(chk,([int(a) for a in ARG] or range(1,37))): print(l)

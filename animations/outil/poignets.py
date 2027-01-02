"""Angles des poignets, image par image, compares aux animations du jeu.  poignets.py jeu | nos [dossier] [n...]
Pour chaque main : torsion (autour de l'avant-bras, + vers la pronation du repos), flexion et inclinaison, en degres depuis le repos."""
import sys, os, zipfile
import numpy as np
from scipy.spatial.transform import Rotation as Ro
sys.path.insert(0,'/tmp/an')
import gestes, objets
g=objets.RIGS(); r=g.r
def series(c,b):
    t=c.tracks.get(r.hashes[b],{}).get(2)
    if t is None: return None
    return np.array([t.pair(f)[0] for f in range(c.frame_count)],float)
AX={}
for s_ in 'lr':                                                            # axes de la main au repos, dans son repere : flexion (vers la paume), inclinaison (vers le pouce)
    b_=g.b(s_+'_hand'); f0,p0=g.hand_axes(s_); I=g.R0[b_].inv(); hinge=gestes.unit(np.cross([0,1.,0],I.apply(p0))); AX[s_]=(hinge,gestes.unit(np.cross(hinge,[0,1.,0])))
def split(q,s):
    """q = torsion puis flexion : q main/avant-bras depuis le repos. Rend torsion, flexion, inclinaison."""
    q=np.atleast_2d(q); q=np.where(q[:,3:]<0,-q,q); t=2*np.arctan2(q[:,1],q[:,3]); t=(t+np.pi)%(2*np.pi)-np.pi; T=Ro.from_rotvec(np.c_[0*t,t,0*t]); v=(T.inv()*Ro.from_quat(q)).as_rotvec()
    return np.degrees(np.c_[t*(1 if s=='l' else -1),v@AX[s][0],v@AX[s][1]*(1 if s=='l' else -1)])
def angles(c):
    o={}
    for s in 'lr':
        b=g.b(s+'_hand'); q=series(c,b)
        if q is None or len(q)<2 or (np.linalg.norm(q,axis=1)<.5).any(): continue
        o[s]=split((g.q0[b].inv()*Ro.from_quat(q)).as_quat(),s)
    return o
if __name__=='__main__':
    if sys.argv[1]=='jeu':
        z=zipfile.ZipFile('/mnt/project-files/animations-sims4/sources/reference-ts3.zip'); A=[];W=[];k=0
        for f in z.namelist():
            if not f.startswith('clips/'): continue
            try:
                d=z.read(f); d=g.pkg.refpack(d) if d[1]==0xFB else d; c=g.cm.read(d)
            except Exception: continue
            if c.name[:2]!='a_' and c.name[:4] not in('a2a_','a2o_') or not c.name.endswith(('_x','_y')): continue
            o=angles(c); k+=bool(o)
            for s,a in o.items():
                A.append(a[::3]); m=abs(a).max(0); W.append((m,c.name,s))
        A=np.concatenate(A); print(k,'clips',len(A),'images')
        for i,n in enumerate(('torsion','flexion','inclinaison')): print(n,'p0.5 p1 p5 p50 p95 p99 p99.5 ',np.percentile(A[:,i],[.5,1,5,50,95,99,99.5]).round())
        sw=np.hypot(A[:,1],A[:,2]); print('ecart de l axe p50 95 99 99.5',np.percentile(sw,[50,95,99,99.5]).round())
        np.save('/tmp/jeu.npy',A)
    else:
        for n in [int(x) for x in sys.argv[3:]] or sorted(gestes.every()):
            p=os.path.join(sys.argv[2],gestes.NAME%n+'.clip')
            if not os.path.exists(p): continue
            o=angles(g.cm.read(open(p,'rb').read())); l=''
            for s,a in o.items(): l+='  %s torsion %4d..%4d flex %4d..%4d incl %4d..%4d axe %3d'%(s,a[:,0].min(),a[:,0].max(),a[:,1].min(),a[:,1].max(),a[:,2].min(),a[:,2].max(),np.hypot(a[:,1],a[:,2]).max())
            print('%2d'%n+l)

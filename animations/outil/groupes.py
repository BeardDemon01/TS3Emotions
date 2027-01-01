"""GIF de groupe : python3 groupes.py <nom> 2,3,4,5,6,7"""
import sys,time
name,ids=sys.argv[1],[int(x) for x in sys.argv[2].split(',')]
exec(open('rendu.py').read().split("if __name__ == '__main__'")[0])
from PIL import ImageFont
import textwrap
W,H,T=300,350,44
font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',14)
E=gestes.every(); CL={n:load(n) for n in ids}; PR={n:things(n) for n in ids}
def one(a):
    n,t=a; c=CL[n]; f=min(int(round(t*30)),c.frame_count-1)
    im=Image.new('RGB',(W,H+T),(244,246,249)); im.paste(draw(body(c,f,PR[n]),32,W,H,2,(0,.72 if gestes.KID else 1.02,.05),1.65 if gestes.KID else 2.3),(0,T)); d=ImageDraw.Draw(im)
    for i,l in enumerate(textwrap.wrap('%d. %s'%(n,E[n]['name']),30)[:2]): d.text((8,5+17*i),l,fill=(30,40,60),font=font)
    return im
if __name__=='__main__':
    from multiprocessing import Pool
    L=max(E[n]['length'] for n in ids); ts=np.arange(0,L,.08); t0=time.time()
    with Pool(4) as p: r=p.map(one,[(n,t) for t in ts for n in ids],8)
    R=(len(ids)+1)//2; fr=[]
    for k in range(len(ts)):
        im=Image.new('RGB',(W*2+4,(H+T+4)*R),(255,255,255))
        for i in range(len(ids)): im.paste(r[k*len(ids)+i],((W+4)*(i%2),(H+T+4)*(i//2)))
        fr.append(im)
    mix=Image.new('RGB',(fr[0].width*3,fr[0].height)); [mix.paste(fr[int(len(fr)*v)],(fr[0].width*i,0)) for i,v in enumerate((.1,.5,.8))]; pal=mix.quantize(255,method=Image.Quantize.MAXCOVERAGE)
    q=[i.quantize(palette=pal,dither=0) for i in fr]; q[0].save('gif/%s.gif'%name,save_all=True,append_images=q[1:],duration=[80]*(len(q)-1)+[600],loop=0,optimize=True)
    import os; print(name,len(q),os.path.getsize('gif/%s.gif'%name)/1e6,'Mo',round(time.time()-t0),'s')

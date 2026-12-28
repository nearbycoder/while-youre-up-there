"""What is in a baked model: tools/peek.py ladder_base     corners, triangles, how dark, and how many triangles face away from their own normals"""
import struct,sys
for name in sys.argv[1:]:
    b=open(f'game/Assets/Resources/Models/{name}.bytes','rb').read(); o=0
    def U():
        global o; v=struct.unpack_from('<i',b,o)[0]; o+=4; return v
    def S():
        global o; n=U(); s=b[o:o+n].decode(); o+=n; return s
    S(); n=U(); print(name)
    for k in range(n):
        node,mat=S(),S(); c=U(); d=U(); lo=struct.unpack_from('<3f',b,o); sz=struct.unpack_from('<3f',b,o+12); o+=24
        P=[tuple(lo[j]+x/65535*sz[j] for j,x in enumerate(struct.unpack_from('<3H',b,o+6*i))) for i in range(c)]; o+=6*c
        N=[struct.unpack_from('<3bB',b,o+4*i) for i in range(c)]; o+=4*c; D=None
        if d: D=[b[o+4*i:o+4*i+4] for i in range(c)]; o+=4*c
        m=U(); w=c>65535; I=struct.unpack_from('<%d%s'%(m,'i' if w else 'H'),b,o); o+=m*(4 if w else 2); bad=0
        for t in range(0,m,3):
            a,e,f=(P[I[t+j]] for j in range(3)); u=[e[j]-a[j] for j in range(3)]; v=[f[j]-a[j] for j in range(3)]; x=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]); q=sum(x[j]*sum(N[I[t+i]][j] for i in range(3)) for j in range(3)); bad+=q<0
        dye='' if not D else ' dye '+','.join(str(sum(x[j] for x in D)//max(1,c)) for j in range(4))
        print(f'  {node:9}{mat:11}{m//3:7} tris  shade {sum(x[3] for x in N)/max(1,c)/127:.2f}  away {bad*3/max(1,m):.2f}{dye}  size '+' '.join('%.2f'%s for s in sz))

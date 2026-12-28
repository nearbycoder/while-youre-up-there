"""What an evening on the mountain is like: python3 tools/odds.py build/odds/*.txt
Takes the tries of Course.Clumsy, sends a few thousand people up with those odds and those falls, and says how long they take and where they lose the time."""
import sys, random, statistics as st
S={}
for f in sys.argv[1:]:
    for l in open(f, errors='ignore'):
        if 'LAB ODDS' not in l: continue
        k,reg,name,y0,y1,ok,why,tries=l.split('LAB ODDS ')[1].strip().split(';'); S[int(k)]=dict(reg=reg,name=name,y0=float(y0),y1=float(y1),ok=ok,why=why,t=[tuple(map(float,x.split(','))) for x in tries.split()])
n=len(S); ks=sorted(S); assert ks==list(range(n)),ks
def back(k,dad,lad):
    y=min(dad,lad+1.5); j=k
    while j>0 and S[j]['y0']>y+1.2: j-=1
    return j
random.seed(1); times=[]; spent=[0]*n; falls=[]; big=[]
for run in range(1500):
    k=0; T=0; seen=[0]*n; nf=nb=0
    while k<n and T<100*3600:
        g,u,d,l=random.choice(S[k]['t']); seen[k]+=1; think=22/(1+seen[k]*.35)+2; T+=u+think; spent[k]+=u+think
        if g: k+=1
        else:
            j=back(k,d,l); nf+=1; nb+=k-j>=4; k=j
    times.append(T/3600); falls.append(nf); big.append(nb)
tot=sum(spent); q=sorted(times)
for k in ks:
    s=S[k]; bad=[t for t in s['t'] if not t[0]]; lost=[k-back(k,b[2],b[3]) for b in bad]; print(f"{k:2} {s['reg'][:9]:9} {s['name'][:22]:22} {s['ok']:>6}  steps lost {sum(lost)/max(1,len(lost)):4.1f} worst {max(lost or [0]):2}  {100*spent[k]/tot:4.1f}% of the time  {s['why'][:50]}")
print(f"median {st.median(times):.1f} h, fast tenth {q[len(q)//10]:.1f} h, slow tenth {q[len(q)*9//10]:.1f} h, failures {st.median(falls):.0f}, falls that cost four steps or more {st.median(big):.0f}")

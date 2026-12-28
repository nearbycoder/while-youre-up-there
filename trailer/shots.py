"""Films the trailer with the robot and a few pushes: python3 trailer/shots.py [preview] [name ...]   -> build/film/<name>/*.jpg (preview: small, 15 a second, and one contact sheet each)
Every shot is the real game with the camera taken off its tripod. Needs tools/dev.sh first."""
import subprocess, sys, os, concurrent.futures as cf
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); B='new; skip; hold; '
S={
 # name: what happens
 'home':   B+'best 2; gary 0,2,-20 0; put -9.6,2.05,-58 20; fly -4.2,2.5,-52.6 -4.9,2.9,-53.2 @@0,1.0,0 @@0,1.1,0 44 40 6; go 0; film F; wait 6; cut',
 'tilt': B+'best 2; put -9.6,2.05,-60 0; fly -5.4,2.7,-63.2 -16,64,-128 @@.6,1.2,2 0,112,160 58 46 7; wait .1; film F; wait 8; cut',
 'porch':  B+'at 1; go 1; until climb; fly @@3.4,.6,-4.6 @@3.6,1.8,-4.4 @@0,1.3,0 @@0,1.2,0 56 52 5; film F; wait 6; cut',
 'street': B+'at 7; go 7; until walk_to_(27.6; fly 22.6,14.8,-15.4 22.2,15.0,-13.4 @@0,1.1,0 @@0,1.1,0 58 52 4; film F; wait 5; cut',
 'escape': B+'at 10; go 10; until climb; fly @@.9,3.2,-5.4 @@.9,4.4,-4.6 @@0,.9,0 @@0,.6,0 66 66 5; film F; wait 6; cut',
 'planks': B+'at 15; go 15; until walk_to_(-4.6; fly @@4.4,1.8,-5.4 @@3,1.6,-6 @@.6,1.1,0 @@.6,1.1,0 60 58 5; film F; wait 6; cut',
 'crane': B+'at 19; go 19; until walk_on; wait 2; fly @@-5.5,3.4,-6 @@4.5,3.2,-6.5 @@0,.6,0 @@0,.6,0 56 56 6; wait .1; film F; wait 7; cut',
 'cranefall': B+'at 19; go 19; until walk_on; wait 1.5; fly @@-3.4,2.6,-4.4 @@-2.6,3.6,-3.4 @@0,.7,0 @@0,.5,0 66 70 4; wait .1; film F; wait .7; off; shove 0,3.6,-5.4; ladshove .8,1,-3.8 1.4,0,1; wait 4.8; cut',
 'wheel': B+'at 24; go 24; until wait_for_the_top; wait 15; fly -9,69,79 -6,72,80 @@.4,.6,0 @@0,.8,0 44 38 9; wait .1; film F; wait 10; cut',
 'track':  B+'at 25; go 25; until walk_to_(-28; wait .6; fly @@-3.6,1.9,-5.6 @@-4.6,1.5,-4.8 @@0,1,0 @@0,1,0 60 58 5; film F; wait 6; cut',
 'coaster': B+'at 25; put -20,77.6,91.1 90; time 0; fly -25.5,79.4,87.4 -25.2,79.2,87.8 @@0,.9,0 @@0,.9,0 60 56 3; film F; wait 16; cut',
 'ship': B+'at 31; go 31; until walk_on; wait 2; fly @@-3,3.4,-7 @@2,2.8,-6.6 @@0,1,0 @@0,1,0 58 54 6; wait .1; film F; wait 7; cut',
 'bridge': B+'at 37; go 37; until walk_to_(13; wait .3; fly @@-5.2,1.9,-3 @@-5.6,2.1,2.2 @@1,.5,0 @@1,.3,0 62 60 5; wait .1; film F; wait 6; cut',
 'bridgefall': B+'at 37; go 37; until walk_to_(13; wait 1.6; fly @@-3,3.4,-4 @@-2,4.4,-3 @@0,.4,0 @@0,.4,0 68 72 4; off; wait .05; film F; wait 5; cut',
 'keepfall': B+'at 41; go 41; until climb; wait 1.6; fly @@5,1.4,-4.4 @@3.6,4,-3.4 @@0,.9,0 @@0,.6,0 62 70 4; wait .1; film F; wait .7; off; ladshove 3.4,0,-1 0,0,-1.6; shove 3.2,1,-1.6; wait 5; cut',
 'gully': B+'at 52; go 52; until walk_to_(-7; wait 1.4; fly @@-1.5,1.8,-5 @@2.6,3.4,-3.2 @@0,.8,0 @@0,.6,0 62 70 5; wait .1; film F; wait .6; off; shove 0,3.6,-5.4; ladshove 0,2,-3.8 1,0,1; wait 9; cut',
 'avalanche': B+'at 49; put -8.6,139.25,247 0; lad -9.4,139.4,245.9 90 90 0; time 45; face 0 20; fly @@2.4,1.5,-4.4 @@3.0,1.1,-3.8 @@-.4,1.9,2 @@-.2,1.6,1 60 64 4; wait .1; film F; wait 7; cut',
 'tower': B+'at 61; go 61; until climb; wait 1.2; fly @@4.4,1.0,-4.4 @@5,3.4,-2.6 @@0,1.3,0 @@0,.6,0 60 58 6; wait .1; film F; wait 7; cut',
 'zap': B+'at 62; time 1; go 62; until climb; wait .5; time 23.2; fly @@4.2,.6,-4.6 @@4.4,1.0,-4.2 @@0,1.6,0 @@0,.8,0 64 62 4; wait .1; film F; wait 6; cut',
 'towerfall': B+'at 62; time 1; go 62; until climb; wait 1; fly @@3.4,2.4,-3.6 @@2.4,4.4,-2.6 @@0,.8,0 @@0,.5,0 66 72 4; wait .1; film F; wait .6; off; ladshove -3,0,-2 1,0,1; shove -3.4,1.2,-3; wait 5; cut',
 'leaving': B+'at 11; put 15.4,27.05,27.6 180; face 180 -20; lad 17.6,27.08,25.5 90 270 0; fly 12.0,29.3,29.6 12.6,29.5,29.0 15.6,27.0,25.6 15.8,25.4,24.2 54 54 4; wait .8; film F; wait .9; ladshove 0,2,-3 .8,.3,0; wait 4.4; cut',
 'gary': B+'at 1; gary 5.2,5.05,-45.2 200; put 3,2.05,-53 20; fly 3.6,6.1,-48.2 3.9,6.05,-47.7 5.2,5.95,-45.2 5.2,6.0,-45.2 34 28 6; wait .1; say gary_watch_1; film F; wait 5; cut',
 'garysnow': B+'at 53; gary -27.4,152.45,267.4 170; fly -26.2,153.7,264.6 -26.4,153.6,265 -27.4,153.35,267.4 -27.4,153.4,267.4 36 30 6; wait .1; say gary_places_5; film F; wait 5; cut',
 'garyfall': B+'at 38; best 90; gary 1.6,108.05,172.0 100; fly 4.0,109.3,170.6 3.8,109.3,170.8 1.6,109,172 1.6,109.05,172 34 28 6; wait .1; say gary_fall_2; film F; wait 5; cut',
 'catapult': B+'at 43; best 109; put 10.2,109.4,206 270; lad 9.6,110.2,206 90 0 0; fly @@5,2.4,-6 @@7,1,-5.5 @@0,.8,0 @@0,.8,0 62 66 4.6; wait .1; film F; wait 7; cut',
 'bulb':   B+'stage 0; at 63; lad 0,192.1,297.6 90 0 0; put 0,196.45,299.4 0; lad .6,196.6,299 90 0 0; bulb; wait .2',
 'lit': B+'at 63; best 196; stage 3; put 0,196.45,299.4 0; lad .1,196.5,299.6 -14 0 0 2.2; face 0 40; wait 2; lit; film F; wait 17; cut',
 'under': B+'best 196; stage 3; put 0,196.45,299.4 0; fly 34,96,20 52,70,-40 0,150,260 0,128,220 62 62 14; wait 1; lit; wait 3; film F; wait 13; cut',
}
if __name__=='__main__':
    a=sys.argv[1:]; pre='preview' in a; names=[n for n in a if n in S] or list(S); out=R+'/build/'+('pre' if pre else 'film'); os.makedirs(out,exist_ok=True)
    def run(n):
        subprocess.run(['rm','-rf',f'{out}/{n}']); extra=['-res','640x360','-fps','15'] if pre else ['-res','1920x1080','-fps','60']
        p=subprocess.run([R+'/tools/play.sh',S[n].replace('film F','film '+n),*extra,'-nohud','1'],env=dict(os.environ,OUT=out),capture_output=True,text=True,timeout=1500)
        fs=sorted(os.listdir(f'{out}/{n}')) if os.path.isdir(f'{out}/{n}') else []
        if pre and fs:
            k=max(1,len(fs)//12); subprocess.run(['ffmpeg','-y','-v','error','-i',f'{out}/{n}/%05d.jpg','-vf',f"select='not(mod(n,{k}))',scale=320:-1,tile=6x2",'-frames:v','1','-q:v','3',f'{out}/{n}.jpg'])
        return n,len(fs),p.stdout.strip().replace('\n',' | ')[-300:]
    with cf.ThreadPoolExecutor(5) as ex:
        for r in ex.map(run,names): print(*r)

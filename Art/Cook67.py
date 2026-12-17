"""Stage the raw voxel lattice in temporary files for geometric cleanup and packing."""
from Stamp67 import *
def cook(i,keep):
    scene=Scene(i);pr=project(scene);tex=atlas(scene)
    t=time.time()
    for part,step,offset,shape in [
        ('field',.25,(-320,-8,-256),(2560,128,2048)),
        ('roof',.5,(-320,24,-256),(1280,256 if i else 32,1024)),
        ('far',1.,(-544,-8,-544),(1088,192 if i else 64,1088))]:
        if keep and part not in keep:continue
        g=raster(scene,pr,tex,step,offset,shape,clip=part=='far')
        if part=='far':g[224:864,:,288:800]=0
        np.save(log/f'{part}{i}.npy',g)
        info('cached',part,i,round(time.time()-t,1),'sec')
        del g;gc.collect()
    info('OK',i)
if __name__=='__main__':
    args=sys.argv[1:]
    for i in [0,1]:
        if str(i) in args or 'both' in args:cook(i,[x for x in args if x in ('field','roof','far')])

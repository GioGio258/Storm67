// Greedy voxel records for the V677 reader. No source scene or old map data.
#include <algorithm>
#include <cstdint>
#include <vector>

extern "C" int quads67(const uint16_t* g,int n,int stride,int solid,uint8_t* out,int limit) {
    const auto at=[=](const int *p){return g[(p[0]*n+p[1])*n+p[2]];};
    std::vector<uint16_t> mask(n*n);
    int count=0;
    for(int axis=0;axis<3;++axis){
        int u=(axis+1)%3,v=(axis+2)%3;
        for(int positive=0;positive<2;++positive){
            for(int i=0;i<n;++i){
                for(int a=0;a<n;++a)for(int b=0;b<n;++b){
                    int p[3];p[axis]=i;p[u]=a;p[v]=b;
                    uint16_t col=at(p);
                    p[axis]+=positive?1:-1;
                    if(col && p[axis]>=0 && p[axis]<n && at(p))col=0;
                    mask[a*n+b]=solid&&col?1:col;
                }
                for(int a=0;a<n;++a)for(int b=0;b<n;++b){
                    auto col=mask[a*n+b];
                    if(!col)continue;
                    int d=b+1;
                    while(d<n && mask[a*n+d]==col)++d;
                    int c=a+1;
                    for(;c<n;++c){
                        bool yes=true;
                        for(int z=b;z<d;++z)if(mask[c*n+z]!=col){yes=false;break;}
                        if(!yes)break;
                    }
                    for(int x=a;x<c;++x)std::fill(mask.begin()+x*n+b,mask.begin()+x*n+d,0);
                    if(count>=limit)return -1;
                    uint8_t* q=out+8*count++;
                    q[axis]=(i+positive)*stride;q[u]=a*stride;q[v]=b*stride;
                    q[3]=axis*2+positive;q[4]=(c-a)*stride;q[5]=(d-b)*stride;q[6]=col&255;q[7]=col>>8;
                }
            }
        }
    }
    return count;
}

extern "C" int runs67(const uint16_t* g,int n,uint8_t* out,int limit) {
    int count=0;
    for(int x=0;x<n;++x)for(int y=0;y<n;++y)for(int z=0;z<n;){
        uint16_t col=g[(x*n+y)*n+z];
        if(!col){++z;continue;}
        int end=z+1;
        while(end<n&&g[(x*n+y)*n+end]==col)++end;
        if(count>=limit)return -1;
        uint8_t* q=out+6*count++;q[0]=x;q[1]=y;q[2]=z;q[3]=end-z;q[4]=col&255;q[5]=col>>8;
        z=end;
    }
    return count;
}

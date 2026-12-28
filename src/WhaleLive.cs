using System;
using System.IO;
using System.IO.Compression;

// Original solver, unchanged: read its solved mount, hinge and ankle centres.
// Cancel ONLY world placement and the root orientation already applied by WhaleMesh.
// Original per-limb ground correction, wrist lead and IK bend remain intact.
internal sealed partial class Cat {
    private Cat(){} // joints-only: no GDI buffers or discarded cat surface
    internal static Cat NewJointReader(){return new Cat();}
    internal void OriginalLocal(Posture posture, V[] dst){
        p=posture; Solve();
        Axes root=Axes.Camera.Turn(p.yaw,p.pitch,p.roll);
        V origin=Axes.Camera.Transform(p.offset+V.Y*p.pivot);
        for(int j=0;j<4;j++){
            dst[3*j]=root.Inverse(mounts[j]-origin)+V.Y*p.pivot;
            dst[3*j+1]=root.Inverse(knees[j]-origin)+V.Y*p.pivot;
            dst[3*j+2]=root.Inverse(paws[j]-origin)+V.Y*p.pivot;
        }
    }
}
internal sealed partial class WhaleMesh {
    private LiveSkin live;
    internal bool HasLive {get{return live!=null;}}
    internal bool DisableLive; // QA-only A/B switch, false by default.
    internal V[] LiveTargets {get{return live==null?null:live.Out;}}
    internal long LiveInputFrames { get {return live==null?0:live.Steps;} }
    internal int LiveVertexCount {get{return live==null?0:live.Used;}}
    internal V QAProjectedVertex(int i){return new V(vertices[i].x,vertices[i].y,vertices[i].z);}
    private void ReadLive(string asset){
        string path=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(asset)),"OhWhale.live");
        if(!File.Exists(path)) return;
        try{live=new LiveSkin(path,vertices.Length,idle[0]);}
        catch(Exception e){if(!(e is IOException || e is UnauthorizedAccessException || e is InvalidDataException))throw;live=null;}
    }
    // R3 runtime keeps the original Cat Step()/Solve() as the only motion planner;
    // it does not replay any cat trajectory CSV or infer limb positions from a clip name.
    sealed class LiveSkin {
        readonly Cat cat=Cat.NewJointReader();
        readonly V[] neutral=new V[12], catRest=new V[12], catNow=new V[12];
        internal readonly V[] Out=new V[12];
        readonly Affine[] transforms=new Affine[8];
        readonly byte[] weights;
        readonly int[] first,last;
        readonly V[] authoredAnchors=new V[4];
        readonly int[] anchorVertex=new int[4*6];
        readonly double[] anchorWeight=new double[4*6];
        int[] nearId=new int[6];double[] nearD=new double[6];
        internal int Used;
        internal long Steps;
        internal LiveSkin(string file,int n,short[] xyz){
            if(new FileInfo(file).Length>1024*1024)throw new InvalidDataException("Live map too large");
            using(var f=File.OpenRead(file))using(var gz=new GZipStream(f,CompressionMode.Decompress))using(var r=new BinaryReader(gz)){
                if(r.ReadUInt32()!=0x314C5750 || r.ReadInt32()!=n || r.ReadInt32()!=4)throw new InvalidDataException("Incompatible live map");
                for(int i=0;i<12;i++){
                    var q=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()); if(!(q.Squared<30000))throw new InvalidDataException("Invalid live landmark");
                    neutral[i]=q;
                }
                weights=r.ReadBytes(n*8);if(weights.Length!=n*8 || r.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Incomplete live map");
            }
            first=new int[n];last=new int[n];
            for(int i=0;i<n;i++){int a=8,b=0,sum=0;for(int j=0;j<8;j++){int w=weights[i*8+j];if(w!=0){a=Math.Min(a,j);b=Math.Max(b,j);sum+=w;}}if(sum>255)throw new InvalidDataException("Invalid live weights");first[i]=a;last[i]=b;if(a<=b)Used++;}
            if(Used<8)throw new InvalidDataException("Empty live map");
            cat.OriginalLocal(Posture.Stand(),catRest);
            // Anchor each chain to the same group of nearby torso vertices in the blended art.
            // Prefer unweighted torso points local to this socket to avoid applying the
            // sampled old hand movement as a second hand swing.
            for(int l=0;l<4;l++){
                V root=neutral[3*l];
                if((neutral[3*l+1]-root).Length<.25 || (neutral[3*l+2]-neutral[3*l+1]).Length<.25)throw new InvalidDataException("Collapsed limb");
                for(int k=0;k<6;k++){nearD[k]=Double.MaxValue;nearId[k]=0;}
                for(int i=0;i<n;i++){
                    int weight=0;for(int j=0;j<8;j++)weight+=weights[8*i+j];
                    if(weight>48)continue;
                    V q=I3(xyz,3*i); double d=(q-root).Squared;
                    for(int k=0;k<6;k++)if(d<nearD[k]){
                        for(int z=5;z>k;z--){nearD[z]=nearD[z-1];nearId[z]=nearId[z-1];}
                        nearD[k]=d;nearId[k]=i;break;
                    }
                }
                double sum=0;for(int k=0;k<6;k++){anchorVertex[l*6+k]=nearId[k];double w=1/(1+nearD[k]);sum+=w;anchorWeight[l*6+k]=w;}
                if(sum==0 || Double.IsInfinity(1/sum))throw new InvalidDataException("Invalid socket calibration");
                for(int k=0;k<6;k++)anchorWeight[l*6+k]/=sum;
            }
        }
        static V I3(short[] a,int j){return new V(a[j]*Inv,a[j+1]*Inv,a[j+2]*Inv);}
        static V Blend3(short[] a,short[] b,float t,int j){return new V(Mix(a[j],b[j],t)*Inv,Mix(a[j+1],b[j+1],t)*Inv,Mix(a[j+2],b[j+2],t)*Inv);}
        internal void Prepare(BodySkin bkmap,Posture p,float locomotion,short[] rest,short[] a,short[] b,float t,short[] c,short[] d,float u,short[] ak,short[] bk,float tk,short[] af,short[] bf,float tf,float fade){
            cat.OriginalLocal(p,catNow); Steps++;
            for(int l=0;l<4;l++){
                V shift=new V();
                for(int k=0;k<6;k++){
                    int j=3*anchorVertex[l*6+k]; V sample=V.Mix(Blend3(a,b,t,j),Blend3(c,d,u,j),locomotion);
                    if(ak!=null||af!=null){V prev=af!=null?Blend3(af,bf,tf,j):sample;V next=ak!=null?Blend3(ak,bk,tk,j):sample;sample=V.Mix(prev,next,fade);}
                    shift+=(sample-I3(rest,j))*anchorWeight[l*6+k];
                }
                authoredAnchors[l]=shift;
                int r=l*3;
                V b0=neutral[r],h0=neutral[r+1],e0=neutral[r+2],a0=catRest[r],b1=catRest[r+1],c0=catRest[r+2];
                double l0=(h0-b0).Length,l1=(e0-h0).Length;
                double scale=(l0+l1)/Math.Max(1,(b1-a0).Length+(c0-b1).Length);
                V socket=b0+shift; if(bkmap!=null) socket+=bkmap.Shift(socket,l<2?1:0);
                V wanted=e0+(catNow[r+2]-c0)*scale;
                // A planted target retains its original ground height, not just its local height.
                // Use model-space world-up after undoing root orientation; root offset/jump
                // is applied once by the renderer. Near lift-off blend the constraint out.
                var axes=Axes.Camera.Turn(p.yaw,p.pitch,p.roll);
                V localUp=axes.Inverse(Axes.Camera.up);
                double rootHeight=p.offset.y+p.pivot*(1-localUp.y);
                double sourceWorld=rootHeight+localUp.Dot(catNow[r+2]);
                double wantedWorld=rootHeight+localUp.Dot(wanted);
                double targetWorld=e0.y+(sourceWorld-c0.y)*scale+p.offset.y*(1-scale);
                double support=(1-Ease.Ramp(p.Foot(l).y,.6,6))*(1-p.tuck);
                wanted+=localUp*((targetWorld-wantedWorld)*Ease.Limit(support));
                // Plane hint uses the original solved elbow, including its lateral deviation on swats.
                V hint=h0+(catNow[r+1]-b1)*scale;
                V ray=wanted-socket; V axis=ray.Unit((e0-b0).Unit(V.Y*(-1)));
                double maxReach=l0+l1,eps=maxReach*.00001;
                double reach=Ease.Bound(ray.Length,Math.Abs(l0-l1)+eps,maxReach-eps);
                double along=Ease.Bound((l0*l0-l1*l1+reach*reach)/(2*reach),-l0,l0);
                double off=Math.Sqrt(Math.Max(0,l0*l0-along*along));
                V pref=(hint-socket).Reject(axis);
                V refPole=(h0-b0).Reject(axis);
                V pole=pref.Unit(refPole.Unit((Math.Abs(axis.y)<.9?V.Y:V.Z).Reject(axis).Unit(V.X)));
                V h=socket+axis*along+pole*off, tip=socket+axis*reach;
                Out[r]=socket;Out[r+1]=h;Out[r+2]=tip;
                transforms[2*l]=Affine.Between(b0,h0,socket,h);
                transforms[2*l+1]=Affine.Between(h0,e0,h,tip);
            }
        }
        struct Affine{
            public V x,y,z,o;
            static V Rotate(V q,V k,double cos){
                // k is cross(from,to); Rodrigues without atan2.
                return q+k.Cross(q)+k.Cross(k.Cross(q))*(1.0/(1+cos));
            }
            public static Affine Between(V a,V b,V c,V d){
                V f=(b-a).Unit(V.Y),t=(d-c).Unit(f); double cos=Ease.Bound(f.Dot(t),-1,1); V k=f.Cross(t); Affine m=new Affine();
                if(cos<-.99999){V s=(Math.Abs(f.y)<.9?V.Y:V.X).Reject(f).Unit(V.Z);m.x=s*(2*s.x)-V.X;m.y=s*(2*s.y)-V.Y;m.z=s*(2*s.z)-V.Z;}
                else {m.x=Rotate(V.X,k,cos);m.y=Rotate(V.Y,k,cos);m.z=Rotate(V.Z,k,cos);}
                m.o=c-m.x*a.x-m.y*a.y-m.z*a.z;return m;
            }
        }
        // All values m/n/o are packed fixed-point 256; convert affine offset once per influence.
        internal void Apply(int i,short[] rest,int j,ref float m,ref float n,ref float o){
            int a=first[i],b=last[i];if(a>b)return;
            float x0=rest[j],y0=rest[j+1],z0=rest[j+2],dm=0,dn=0,doz=0;int sum=0;
            for(int k=a;k<=b;k++){int w=weights[i*8+k];if(w==0)continue;
                Affine g=transforms[k];sum+=w;
                dm+=w*(float)(g.x.x*x0+g.y.x*y0+g.z.x*z0+256*g.o.x);
                dn+=w*(float)(g.x.y*x0+g.y.y*y0+g.z.y*z0+256*g.o.y);
                doz+=w*(float)(g.x.z*x0+g.y.z*y0+g.z.z*z0+256*g.o.z);
            }
            const float wi=1f/255;int rem=255-sum;
            m=(m*rem+dm)*wi;n=(n*rem+dn)*wi;o=(o*rem+doz)*wi;
        }
    }
}


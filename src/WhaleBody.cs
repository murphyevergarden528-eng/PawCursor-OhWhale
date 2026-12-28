using System;
using System.IO;
using System.IO.Compression;
// Optional R3.1 original artist-weight body channels. The active clip is not
// reposed a second time: authored poses keep their body, while pointer gaze
// stays live. Idle/walk and missing-clip actions use the procedural body.
internal sealed partial class WhaleMesh {
    private BodySkin bodySkin;
    internal bool HasBody {get{return bodySkin!=null;}}
    void ReadBodyMap(string asset) {
        string path=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(asset)),"OhWhale.body");
        if(!File.Exists(path))return;
        try{bodySkin=new BodySkin(path,vertices.Length);}
        catch(Exception e){if(!(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException))throw;bodySkin=null;}
    }
    sealed class BodySkin {
        readonly V[] piv=new V[3], trans=new V[3];
        readonly Axes[] rot=new Axes[3];
        readonly int[] start,stop;
        readonly byte[] w;
        static readonly Posture rest=Posture.Stand();
        static readonly Axes ident=new Axes(V.X,V.Y,V.Z);
        static V Limit(V q,double n){double l=q.Length;return l<=n?q:q*(n/l);}
        internal BodySkin(string file,int n){
            if(new FileInfo(file).Length>1024*1024)throw new InvalidDataException("Body map too large");
            using(var f=File.OpenRead(file))using(var z=new GZipStream(f,CompressionMode.Decompress))using(var r=new BinaryReader(z)){
                if(r.ReadUInt32()!=0x31425750 || r.ReadInt32()!=n)throw new InvalidDataException("Body map topology");
                for(int j=0;j<3;j++){piv[j]=new V(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());if(!(piv[j].Squared<30000))throw new InvalidDataException("Body pivot");}
                w=r.ReadBytes(3*n);if(w.Length!=3*n||r.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Body map length");
            }
            start=new int[n];stop=new int[n];for(int i=0;i<n;i++){int a=3,b=0,s=0;for(int j=0;j<3;j++){int q=w[i*3+j];if(q>0){a=Math.Min(j,a);b=Math.Max(j,b);s+=q;}}if(s>255)throw new InvalidDataException("Body weights");start[i]=a;stop[i]=b;}
        }
        internal void Prepare(Posture p,float art){
            double live=1-art, gaze=art;
            V dc=p.chest-rest.chest,dh=p.hips-rest.hips,dhead=p.HeadCenter-rest.HeadCenter;
            V spine=p.chest-p.hips,sp0=rest.chest-rest.hips;
            double inclination=Ease.Bound(Math.Atan2(spine.y,Math.Max(1,spine.z))-Math.Atan2(sp0.y,sp0.z),-.65,.75);
            rot[0]=ident.Turn(0,-inclination*.24*live,p.hipTilt*.55*live);
            rot[1]=ident.Turn(0,-inclination*.38*live,p.chestTilt*.55*live);
            rot[2]=ident.Turn(Ease.Bound(live*.74*p.look.x+gaze*.16*p.gazeX,-.65,.65),
                Ease.Bound(live*(.73*p.look.y-.16*inclination)+gaze*.075*p.gazeY,-.47,.47),
                Ease.Bound(live*.76*p.look.z,-.49,.49));
            trans[0]=Limit(dh*(.34*live),7);trans[1]=Limit(dc*(.37*live),8);
            trans[2]=Limit(dhead*(.41*live),10);
            // Do not put the lower edge of the huge head below its low neutral
            // support plane when moving from the cat's tall stand to a low crouch.
            trans[2].y=Math.Max(-3.0,trans[2].y);
        }
        internal V Shift(V q,int k){
            V pivot=piv[k],rel=q-pivot;
            return rot[k].Transform(rel)-rel+trans[k];
        }
        internal void Apply(int i,float x,float y,float z,ref float m,ref float n,ref float o){
            if(start[i]>stop[i])return;
            V q=new V(x*Inv,y*Inv,z*Inv),dx=new V();
            for(int j=start[i];j<=stop[i];j++){var ww=w[3*i+j];if(ww!=0)dx+=Shift(q,j)*ww;}
            const float factor=256f/255;m+=(float)dx.x*factor;n+=(float)dx.y*factor;o+=(float)dx.z*factor;
        }
    }
}

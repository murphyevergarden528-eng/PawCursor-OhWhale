using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;

// One offline-baked mesh in model coordinates (+Y up, +Z forward).
// Material UV/indices are static; each clip key is an array of quantized XYZs.
internal struct WhaleMotion
{
    public string Key,Previous;
    public float Phase,PreviousPhase,Blend;
}
internal sealed partial class WhaleMesh : IDisposable
{
    struct Vertex { public float x,y,z; public ushort u,v; }
    struct Texture { public int w,h; public uint[] px; }
    const int MaxVertices=150000, MaxTriangles=200000;
    const float Inv=1f/256f;
    const string FileName="OhWhale.paw3d";
    readonly Texture[] images;
    Texture closedFace,voicedFace;
    public bool HasClosedFace { get { return closedFace.px!=null; } }
    public bool HasVoicedFace { get { return voicedFace.px!=null; } }
    readonly int[] indices;
    readonly byte[] materials;
    readonly short[][] idle,walk;
    readonly Dictionary<string,short[][]> clips = new Dictionary<string,short[][]>(StringComparer.Ordinal);
    public string ClipIssue { get; private set; }
    public long ClipBytes { get; private set; }
    public int ClipCount { get { return clips.Count; } }
    public bool HasClip(string key){return key!=null && clips.ContainsKey(key);}
    public IEnumerable<string> ClipKeys { get { return clips.Keys; } }
    static readonly HashSet<string> validNames=new HashSet<string>("wash knead pounce meow pawLeft pawRight pawBoth roll purr360 spinFall sleep wake run sit lieDown loading earScratch peekBug pet startle".Split(' '), StringComparer.Ordinal);
    readonly Vertex[] vertices;
    readonly int maxXyz;
    // Cat-body pivots and the whale silhouette are not identical. Ground only
    // tumble/fall poses using their own deformed support geometry. A percentile
    // rather than a single extreme avoids elevating the entire body for one fringe.
    float[] groundHeights;
    public float LastFloorLift {get;private set;}
    static float SelectLevel(float[] q,int k) {
        int lo=0,hi=q.Length-1;
        while(lo<hi){
            float v=q[lo+(hi-lo)/2];int i=lo,j=hi;
            while(i<=j){
                while(q[i]<v)i++;
                while(q[j]>v)j--;
                if(i<=j){float t=q[i];q[i++]=q[j];q[j--]=t;}
            }
            if(k<=j)hi=j;else if(k>=i)lo=i;else return q[k];
        }
        return q[k];
    }
    const float GroundQuantile=.02f;
    int dimension;
    float[] depth;
    Bitmap stage;
    float[] stageDepth;
    public static string AssetPath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, FileName); } }
    public static bool Available { get { return File.Exists(AssetPath); } }
    public static WhaleMesh TryLoad()
    {
        return TryLoad(AssetPath);
    }
    internal static WhaleMesh TryLoad(string path) {
        if(path==null)return null;
        try { return new WhaleMesh(path); }
        catch (IOException e) { Trace.WriteLine(e); return null; }
        catch (InvalidDataException e) { Trace.WriteLine(e); return null; }
        catch (UnauthorizedAccessException e) { Trace.WriteLine(e); return null; }
    }
    static int Count(BinaryReader r,int min,int max)
    {
        int k=r.ReadInt32(); if(k<min || k>max) throw new InvalidDataException("PAW3D size"); return k;
    }
    internal WhaleMesh(string path)
    {
        FileInfo file=new FileInfo(path);
        if(file.Length>128L*1024*1024) throw new InvalidDataException("PAW3D file size");
        using(var f=file.OpenRead())
        using(var zip=new GZipStream(f,CompressionMode.Decompress))
        using(var r=new BinaryReader(zip))
        {
            if(r.ReadUInt32()!=0x314D5750u) throw new InvalidDataException("PAW3D header");
            int nv=Count(r,3,MaxVertices), nt=Count(r,1,MaxTriangles), ni=Count(r,1,32);
            int nk0=Count(r,1,256), nk1=Count(r,2,256);
            maxXyz=3*nv;
            if((long)maxXyz*(nk0+nk1)*2>96L*1024*1024) throw new InvalidDataException("PAW3D key budget");
            vertices=new Vertex[nv]; indices=new int[nt*3]; materials=new byte[nt]; images=new Texture[ni];
            long texels=0;
            for(int t=0;t<ni;t++)
            {
                int w=Count(r,1,2048), h=Count(r,1,2048);
                texels+=(long)w*h;
                if(texels>8L*1024*1024) throw new InvalidDataException("PAW3D texture budget");
                var p=new uint[w*h]; for(int i=0;i<p.Length;i++) p[i]=r.ReadUInt32();
                images[t]=new Texture{w=w,h=h,px=p};
            }
            for(int i=0;i<nv;i++) { vertices[i].u=r.ReadUInt16(); vertices[i].v=r.ReadUInt16(); }
            for(int i=0;i<nt;i++)
            {
                materials[i]=r.ReadByte();
                if(materials[i]>=ni) throw new InvalidDataException("PAW3D invalid material");
                indices[3*i]=Count(r,0,nv-1); indices[3*i+1]=Count(r,0,nv-1); indices[3*i+2]=Count(r,0,nv-1);
            }
            idle=ReadKeys(r,nk0); walk=ReadKeys(r,nk1);
            if(r.BaseStream.ReadByte()!=-1) throw new InvalidDataException("PAW3D trailing bytes");
        }
        ReadActions(path); ReadLive(path); ReadBodyMap(path);
        if(ClipCount>0){
            closedFace=TryFace(path,"OhWhale.face-sleep.png",images[0]);
            voicedFace=TryFace(path,"OhWhale.face-meow.png",images[0]);
        }
    }
    static int PngDimension(byte[] h,int k){return (h[k]<<24)|(h[k+1]<<16)|(h[k+2]<<8)|h[k+3];}
    static unsafe Texture TryFace(string asset,string name,Texture original) {
        // Optional, fixed-size PNG face overlays only; never load an unbounded image.
        string path=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(asset)),name);
        if(!File.Exists(path))return new Texture();
        try {
            using(var fs=File.OpenRead(path)){
                if(fs.Length<33 || fs.Length>8L*1024*1024)return new Texture();
                var head=new byte[24];if(fs.Read(head,0,24)!=24)return new Texture();
                if(head[0]!=137||head[1]!=80||head[2]!=78||head[3]!=71||
                   head[12]!=73||head[13]!=72||head[14]!=68||head[15]!=82||
                   PngDimension(head,16)!=original.w||PngDimension(head,20)!=original.h)return new Texture();
                fs.Position=0;
                using(var bmp=new Bitmap(fs)){
                    if(bmp.Width!=original.w||bmp.Height!=original.h)return new Texture();
                    var rect=new Rectangle(0,0,bmp.Width,bmp.Height);
                    var bits=bmp.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    try{
                        var data=new uint[bmp.Width*bmp.Height];
                        for(int y=0;y<bmp.Height;y++){
                            uint* row=(uint*)((byte*)bits.Scan0+y*bits.Stride);
                            for(int x=0;x<bmp.Width;x++)data[y*bmp.Width+x]=row[x];
                        }
                        return new Texture{w=bmp.Width,h=bmp.Height,px=data};
                    }finally{bmp.UnlockBits(bits);}
                }
            }
        }catch(Exception e){
            if(!(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is System.Runtime.InteropServices.ExternalException||e is OutOfMemoryException))throw;
            Trace.WriteLine(e);return new Texture();
        }
    }
    static uint FaceColor(uint basis,uint changed,int weight) {
        if(weight==255)return (basis & 0xff000000u)|(changed & 0x00ffffffu);
        int x=255-weight;
        uint rr=(uint)((((basis>>16)&255)*x+((changed>>16)&255)*weight+127)/255);
        uint gg=(uint)((((basis>>8)&255)*x+((changed>>8)&255)*weight+127)/255);
        uint bb=(uint)(((basis&255)*x+(changed&255)*weight+127)/255);
        return (basis&0xff000000u)|(rr<<16)|(gg<<8)|bb;
    }
    void ReadActions(string asset)
    {
        string path=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(asset)),"OhWhale.actions");
        if(!File.Exists(path)){ClipIssue="Action pack not present";return;}
        try {
            if(new FileInfo(path).Length>96L*1024*1024)throw new InvalidDataException("Action pack length");
            using(var f=File.OpenRead(path))
            using(var gz=new GZipStream(f,CompressionMode.Decompress))
            using(var reader=new BinaryReader(gz))
            {
                if(reader.ReadUInt32()!=0x31415750u || reader.ReadInt32()!=vertices.Length)throw new InvalidDataException("Incompatible action topology");
                int count=Count(reader,1,validNames.Count);
                for(int i=0;i<count;i++){
                    int n=reader.ReadByte();
                    if(n<1||n>24)throw new InvalidDataException("Invalid action identifier");
                    var nameBytes=reader.ReadBytes(n);
                    if(nameBytes.Length!=n)throw new EndOfStreamException();
                    string key=System.Text.Encoding.ASCII.GetString(nameBytes);
                    if(!validNames.Contains(key)||clips.ContainsKey(key))throw new InvalidDataException("Unknown or duplicate action: "+key);
                    int keys=Count(reader,2,256);long bytes=2L*maxXyz*keys;
                    if(ClipBytes+bytes>96L*1024*1024)throw new InvalidDataException("Action key memory cap");
                    clips.Add(key,ReadKeys(reader,keys)); ClipBytes+=bytes;
                }
                if(reader.BaseStream.ReadByte()!=-1)throw new InvalidDataException("Extra action data");
            }
        } catch(Exception e){
            if(!(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException))throw;
            clips.Clear();ClipBytes=0;ClipIssue=e.Message;Trace.WriteLine(e);
        }
    }
    bool ActionSample(string name,float phase,out short[] a,out short[] b,out float t)
    {
        short[][] keys;
        if(name==null||!clips.TryGetValue(name,out keys)){a=b=null;t=0;return false;}
        float k=Math.Max(0,Math.Min(1,phase))*(keys.Length-1);int i=(int)k;
        a=keys[i];b=keys[Math.Min(i+1,keys.Length-1)];t=k-i;return true;
    }
    short[][] ReadKeys(BinaryReader r,int count)
    {
        var keys=new short[count][];
        // Bulk reads amortize DeflateStream overhead. The deployed Windows x64 target is little-endian.
        if(!BitConverter.IsLittleEndian)throw new PlatformNotSupportedException();
        byte[] block=new byte[maxXyz*2];
        for(int i=0;i<count;i++) {
            int pos=0;
            while(pos<block.Length){
                int n=r.Read(block,pos,block.Length-pos);
                if(n<=0)throw new EndOfStreamException("Incomplete packed key");
                pos+=n;
            }
            var a=new short[maxXyz]; Buffer.BlockCopy(block,0,a,0,block.Length); keys[i]=a;
        }
        return keys;
    }
    static void Sample(short[][] keys,double phase,out short[] a,out short[] b,out float t)
    {
        double key=(phase-Math.Floor(phase))*keys.Length;
        int i=(int)key; a=keys[i]; b=keys[(i+1)%keys.Length]; t=(float)(key-i);
    }
    static float Mix(short a,short b,float t) { return a+(b-a)*t; }
    public unsafe void DrawDirect(IntPtr px,int side,float x,float y,float unit,Posture p,double elapsed,double stride,float locomotion,WhaleMotion motion=default(WhaleMotion))
    {
        if(px==IntPtr.Zero || side<=0) return;
        if(dimension!=side || depth==null) { dimension=side; depth=new float[side*side]; }
        for(int i=0;i<depth.Length;i++) depth[i]=Single.NegativeInfinity;
        short[] a,b,c,d; float t,u;
        Sample(idle,elapsed/2.4,out a,out b,out t);
        Sample(walk,stride,out c,out d,out u);
        short[] ak,bk,af,bf;float tk,tf;
        bool named=ActionSample(motion.Key,motion.Phase,out ak,out bk,out tk);
        bool fading=ActionSample(motion.Previous,motion.PreviousPhase,out af,out bf,out tf);
        float fade=motion.Blend*motion.Blend*(3-2*motion.Blend);
        var axes=Axes.Camera.Turn(p.yaw,p.pitch,p.roll);
        var anchor=Axes.Camera.Transform(p.offset+V.Y*p.pivot);
        double dx=anchor.x-p.pivot*axes.up.x,dy=anchor.y-p.pivot*axes.up.y,dz=anchor.z-p.pivot*axes.up.z;
        float xs=(float)axes.side.x*unit*Inv,xt=(float)axes.up.x*unit*Inv,xu=(float)axes.nose.x*unit*Inv;
        float ys=(float)axes.side.y*unit*Inv,yt=(float)axes.up.y*unit*Inv,yu=(float)axes.nose.y*unit*Inv;
        float zs=(float)axes.side.z*Inv,zt=(float)axes.up.z*Inv,zu=(float)axes.nose.z*Inv;
        x+=(float)dx*unit; y+=(float)dy*unit;
        bool ground=((named || (live!=null && !DisableLive)) && (motion.Key=="roll"||motion.Key=="spinFall")) ||
                    ((fading || (live!=null && !DisableLive)) && (motion.Previous=="roll"||motion.Previous=="spinFall"));
        float gs=0,gt=0,gu=0,baseG=0;
        if(ground) {
            if(groundHeights==null)groundHeights=new float[vertices.Length];
            gs=(float)axes.side.Dot(Axes.Camera.up)*Inv; gt=(float)axes.up.Dot(Axes.Camera.up)*Inv; gu=(float)axes.nose.Dot(Axes.Camera.up)*Inv;
            baseG=(float)(p.offset.y+p.pivot*(1-axes.up.Dot(Axes.Camera.up)));
        }
        if(bodySkin!=null && !DisableLive) bodySkin.Prepare(p,(fading?1f:0f)*(1-fade)+(named?1f:0f)*fade);
        if(live!=null && !DisableLive) live.Prepare(bodySkin,p,locomotion,idle[0],a,b,t,c,d,u,ak,bk,tk,af,bf,tf,fade);
        for(int i=0,j=0;i<vertices.Length;i++,j+=3)
        {
            float px0=Mix(a[j],b[j],t),py0=Mix(a[j+1],b[j+1],t),pz0=Mix(a[j+2],b[j+2],t);
            float m=px0+(Mix(c[j],d[j],u)-px0)*locomotion;
            float n=py0+(Mix(c[j+1],d[j+1],u)-py0)*locomotion;
            float o=pz0+(Mix(c[j+2],d[j+2],u)-pz0)*locomotion;
            if(named||fading) {
                float m0=fading?Mix(af[j],bf[j],tf):m,n0=fading?Mix(af[j+1],bf[j+1],tf):n,o0=fading?Mix(af[j+2],bf[j+2],tf):o;
                if(named){m=Mix(ak[j],bk[j],tk);n=Mix(ak[j+1],bk[j+1],tk);o=Mix(ak[j+2],bk[j+2],tk);}
                m=m0+(m-m0)*fade;n=n0+(n-n0)*fade;o=o0+(o-o0)*fade;
            }
            if(!DisableLive) {
                float bx=m,by=n,bz=o; if(live!=null) live.Apply(i,idle[0],j,ref m,ref n,ref o);
                if(bodySkin!=null) bodySkin.Apply(i,bx,by,bz,ref m,ref n,ref o);
            }
            if(ground)groundHeights[i]=baseG+gs*m+gt*n+gu*o;
            vertices[i].x=x+xs*m+xt*n+xu*o;
            vertices[i].y=y+ys*m+yt*n+yu*o;
            vertices[i].z=(float)dz+zs*m+zt*n+zu*o;
        }
        LastFloorLift=0;
        if(ground){
            int k=Math.Min(vertices.Length-1,(int)(vertices.Length*GroundQuantile));
            float lift=Math.Max(0,-SelectLevel(groundHeights,k)-.15f);
            LastFloorLift=lift;
            if(lift>0){
                float sy=(float)Axes.Camera.up.y*lift*unit,sz=(float)Axes.Camera.up.z*lift;
                for(int i=0;i<vertices.Length;i++){vertices[i].y+=sy;vertices[i].z+=sz;}
            }
        }
        // Keep the original palette, UVs and alpha. Only expression areas of
        // the alternate atlas differ, so non-expression texels skip all math.
        int lid=(int)(255*(1-Ease.Ramp(p.open,.12,.89))+.5);
        int mouth=(int)(255*Ease.Limit(p.mouth)+.5);
        var snoozeTex=closedFace.px;var voiceTex=voicedFace.px;
        var pixels=(uint*)px;
        for(int i=0,j=0;i<materials.Length;i++,j+=3)
        {
            Vertex v0=vertices[indices[j]],v1=vertices[indices[j+1]],v2=vertices[indices[j+2]];
            float ux=v1.x-v0.x,uy=v1.y-v0.y,vx=v2.x-v0.x,vy=v2.y-v0.y;
            float det=ux*vy-uy*vx;
            if(Math.Abs(det)<.035f) continue;
            int minX=Math.Max(0,(int)Math.Floor(Math.Min(v0.x,Math.Min(v1.x,v2.x))));
            int minY=Math.Max(0,(int)Math.Floor(Math.Min(v0.y,Math.Min(v1.y,v2.y))));
            int maxX=Math.Min(side-1,(int)Math.Floor(Math.Max(v0.x,Math.Max(v1.x,v2.x))));
            int maxY=Math.Min(side-1,(int)Math.Floor(Math.Max(v0.y,Math.Max(v1.y,v2.y))));
            if(maxX<minX || maxY<minY) continue;
            Texture tex=images[materials[i]]; float inv=1f/det;
            bool expression=materials[i]==0 && ((lid>0&&snoozeTex!=null)||(mouth>0&&voiceTex!=null));
            float da=vy*inv,db=-uy*inv, ea=-vx*inv,eb=ux*inv;
            float dz1=v1.z-v0.z,dz2=v2.z-v0.z;
            float tu=(tex.w-1)/65535f,tv=(tex.h-1)/65535f;
            for(int yy=minY;yy<=maxY;yy++)
            {
                float ry=yy+.5f-v0.y,rx=minX+.5f-v0.x;
                float s=da*rx+ea*ry,q=db*rx+eb*ry;
                int pidx=yy*side+minX;
                for(int xx=minX;xx<=maxX;xx++,pidx++,s+=da,q+=db)
                {
                    if(s<-.0001f || q<-.0001f || s+q>1.0001f) continue;
                    float z=v0.z+s*dz1+q*dz2; if(z<=depth[pidx]) continue;
                    int ui=(int)((v0.u+(v1.u-v0.u)*s+(v2.u-v0.u)*q)*tu+.5f);
                    int vi=(int)((v0.v+(v1.v-v0.v)*s+(v2.v-v0.v)*q)*tv+.5f);
                    if(ui<0) ui=0; else if(ui>=tex.w) ui=tex.w-1;
                    if(vi<0) vi=0; else if(vi>=tex.h) vi=tex.h-1;
                    int sampleIdx=ui+vi*tex.w;
                    uint basis=tex.px[sampleIdx],color=basis,alpha=basis>>24;
                    if(expression && alpha>=128){
                        if(lid>0&&snoozeTex!=null&&((snoozeTex[sampleIdx]^basis)&0xffffffu)!=0)color=FaceColor(color,snoozeTex[sampleIdx],lid);
                        if(mouth>0&&voiceTex!=null&&((voiceTex[sampleIdx]^basis)&0xffffffu)!=0)color=FaceColor(color,voiceTex[sampleIdx],mouth);
                    }
                    if(alpha<128) continue;
                    depth[pidx]=z;
                    pixels[pidx]=0xff000000u|color;
                }
            }
        }
    }
    public void DrawStage(Graphics g,Posture p,double elapsed,double stride,float locomotion,WhaleMotion motion=default(WhaleMotion))
    {
        const int n=256;
        if(stage==null) stage=new Bitmap(n,n,PixelFormat.Format32bppPArgb);
        var bits=stage.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try
        {
            unsafe { var dst=(uint*)bits.Scan0; for(int i=0;i<n*n;i++) dst[i]=0; }
            var previousDepth=depth; int previousDimension=dimension;
            depth=stageDepth; dimension=n;
            try { DrawDirect(bits.Scan0,n,n/2,n*.68f,1.35f,p,elapsed,stride,locomotion,motion); }
            finally { stageDepth=depth; depth=previousDepth; dimension=previousDimension; }
        }
        finally { stage.UnlockBits(bits); }
        g.DrawImageUnscaled(stage,-n/2,-(int)(n*.68f));
    }
    public void Dispose() { if(stage!=null) { stage.Dispose(); stage=null; } }
}


using System;
using System.IO;
using System.Collections.Generic;
internal static class PetCatalog {
    const int Last=5;
    static readonly string[] Dir={"","","ShuBubble","AppleLe","Carlton","Ayo"};
    static readonly string[] Zh={"","哦鲸鲸","黍泡泡","苹果乐","Carlton","阿咬"};
    static readonly string[] En={"","OhWhale","Shu Bubble","AppleLe","Carlton","Ayo"};
    // Rest-pose native silhouette heights for the installed character revisions:
    // OhWhale 133, Shu Bubble 101, Carlton 100, measured at the same view and scale.
    // Normalize apparent height to Shu Bubble without changing proportions.
    internal static float DisplayScale(int id) {
        const float shu=2.36f;
        switch(id) {
            case 1: return shu*101f/133f;
            case 2: return shu;
            case 4: return shu*101f/100f;
            default: return 1f;
        }
    }
    internal static float MovementScale(int id) { return (id==2 ? 1.18f : 1f)/DisplayScale(id); }
    internal static int SurfaceBufferLimit(int id) { return DisplayScale(id)>1f ? 2600 : 960; }
    internal static string Label(int id,int lang){return id>=1 && id<=Last?(lang<=1?Zh[id]:En[id]):"";}
    internal static string Asset(int id){return AssetAt(AppDomain.CurrentDomain.BaseDirectory,id);}
    internal static string AssetAt(string root,int id){
        if(id<1||id>Last)return null;
        string dir=id==1?root:Path.Combine(root,"Models",Dir[id]);
        string asset=Path.Combine(dir,"OhWhale.paw3d");
        if(id!=1 && !File.Exists(Path.Combine(dir,"approved.local")))return null;
        return File.Exists(asset)?asset:null;
    }
    internal static int[] Installed(){var list=new List<int>(Last);for(int n=1;n<=Last;n++)if(Asset(n)!=null)list.Add(n);return list.ToArray();}
    internal static int ReadChoice(int[] v){
        if(v.Length>=12)return v[11]>=0 && v[11]<=Last?v[11]:0;
        return v.Length>=10 && v[9]!=0?1:0;
    }
}

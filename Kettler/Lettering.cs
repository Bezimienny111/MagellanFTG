using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Kettler {
    sealed partial class Project {
        public readonly Dictionary<int,MapLabel> Lettering=new Dictionary<int,MapLabel>();
        readonly Dictionary<int,MapLabel> loadedLabels=new Dictionary<int,MapLabel>();
        readonly Dictionary<int,byte>[] originalGround=Enumerable.Range(0,5).Select(i=>new Dictionary<int,byte>()).ToArray();
        Dictionary<int,byte> visibleInk=new Dictionary<int,byte>();
        public int[] Levels {
            get {return Enumerable.Range(0,5).Where(z=>z<3||File.Exists(Path.Combine(Folder,"Map","lightmap"+(z+1)+".tbl"))).ToArray();}
        }
        bool LetteringChanged {
            get {return Lettering.Count!=loadedLabels.Count||Lettering.Except(loadedLabels).Any();}
        }
        public void SetLettering(int id,MapLabel label,Dictionary<int,byte> repairs) {
            MapLabel old;Lettering.TryGetValue(id,out old);
            if(label!=null&&(label.Mask.Count==0||label.Mask.Keys.Any(k=>Pixels[k]!=id)))
                throw new InvalidDataException(L.T("Sprawdź położenie napisu.","Check label placement."));
            var step=new Step{LabelID=id,Shading=true,PreviousLabel=old,NextLabel=label,
                Title="Napis • "+id+" • "+(label==null?Name(id):label.Text),NewPixels=new Dictionary<int,ushort>()};
            foreach(var pair in repairs) {
                // Include even unchanged samples: they are part of the repaired
                // footprint on coarser levels, where the old glyph still exists.
                if(Pixels[pair.Key]!=id)continue;
                step.OldPixels[pair.Key]=Shades.ContainsKey(pair.Key)?Shades[pair.Key]:(ushort)255;
                step.NewPixels[pair.Key]=pair.Value;
            }
            if(old==label&&step.OldPixels.Count==0)return;
            Apply(step,true);Undo.Push(step);Redo.Clear();
        }
        void RefreshInk() {
            visibleInk=Lettering.Count==0?new Dictionary<int,byte>():Tones(0,Lettering.Values,null,null);
        }
        static int Reduced(int k,int z) {return ((k/W)>>z)*W+((k%W)>>z);}
        // W remains the key stride even for coarser native maps. Apply brush
        // changes to the background first, then integrate coverage over each cell.
        public Dictionary<int,byte> Tones(int z,IEnumerable<MapLabel> labels,Dictionary<int,byte> repairs,Dictionary<int,byte> saveGround) {
            var result=new Dictionary<int,byte>(originalGround[z]);
            int area=1<<(2*z);
            var brush=Shades;
            if(repairs!=null&&repairs.Count!=0) {
                brush=new Dictionary<int,byte>(Shades);
                foreach(var e in repairs)brush[e.Key]=e.Value;
            }
            if(z==0)foreach(var e in brush)result[e.Key]=e.Value;
            else foreach(var group in brush.GroupBy(e=>Reduced(e.Key,z))) {
                int sum=group.Sum(e=>(int)e.Value)+(area-group.Count())*Background(z,group.Key);
                result[group.Key]=(byte)((sum+area/2)/area);
            }
            var pigment=new Dictionary<int,int>();
            foreach(var label in labels)foreach(var e in label.Mask) {
                int k=Reduced(e.Key,z);
                byte tone;
                if(!result.TryGetValue(k,out tone))result[k]=tone=Background(z,k);
                if(saveGround!=null)saveGround[k]=tone;
                int sum; pigment.TryGetValue(k,out sum);
                pigment[k]=sum+Math.Max(0,label.Tone-tone)*e.Value;
            }
            foreach(var e in pigment)
                result[e.Key]=(byte)Math.Min(63,result[e.Key]+(e.Value+area*127)/(area*255));
            return result;
        }

        // Historic labels share their pixels with relief. Interpolate only
        // inside the brush, stopping each ray at the first province edge.
        public Dictionary<int,byte> RestoreGround(int id,HashSet<int> mask) {
            var result=new Dictionary<int,byte>();
            foreach(int k in mask) {
                int x=k%W,y=k/W;
                if(!Inset(id,x,y,2))continue;
                double sum=0,weights=0;
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                    if(dx==0&&dy==0)continue;
                    for(int i=1;i<=36;i++) {
                        int u=x+dx*i,v=y+dy*i,j=v*W+u;
                        if(!Inset(id,u,v,2))break;
                        if(mask.Contains(j))continue;
                        byte sample=Ground(j);
                        if(sample>=42)continue;
                        double weight=1.0/(i*i*(dx*dx+dy*dy));
                        sum+=sample*weight;weights+=weight;break;
                    }
                }
                if(weights>0)result[k]=(byte)Math.Round(sum/weights);
            }
            return result;
        }

        // The companion file is optional. Bind it to the actual native tables
        // so an old background cannot be restored onto a different map.
        const string Signature="Kettler Lettering 1";
        static byte[] MapDigest(string folder,int z) {
            using(var h=SHA256.Create())
            using(var stream=File.OpenRead(Path.Combine(folder,"Map","lightmap"+(z+1)+".tbl")))
                return h.ComputeHash(stream);
        }
        static void SaveSamples(BinaryWriter w,Dictionary<int,byte> data) {
            w.Write(data.Count);
            foreach(var pair in data){w.Write(pair.Key);w.Write(pair.Value);}
        }
        static Dictionary<int,byte> ReadSamples(BinaryReader r,int z,bool mask) {
            int count=r.ReadInt32();
            if(count<1||count>(mask?600000:W*H)||count*5L>r.BaseStream.Length-r.BaseStream.Position)throw new InvalidDataException();
            var data=new Dictionary<int,byte>();
            for(int i=0;i<count;i++) {
                int k=r.ReadInt32();byte value=r.ReadByte();
                if(k<0||k%W>=W>>z||k/W>=H>>z||(mask?value==0:value>63))throw new InvalidDataException();
                data.Add(k,value);
            }
            return data;
        }
        void SaveLettering(string stage) {
            using(var w=new BinaryWriter(new FileStream(stage+".kettler",FileMode.CreateNew))) {
                w.Write(Signature);w.Write(Lettering.Count);
                foreach(var pair in Lettering) {
                    var n=pair.Value;
                    w.Write(pair.Key);w.Write(n.Text);w.Write(n.Family);w.Write(n.Height);w.Write(n.Gap);w.Write(n.Tone);
                    foreach(var pt in new[]{n.A,n.C,n.B}){w.Write(pt.X);w.Write(pt.Y);}
                    SaveSamples(w,n.Mask);
                }
                foreach(int z in Levels) {
                    w.Write(z);w.Write(MapDigest(stage,z));
                    var ground=new Dictionary<int,byte>();
                    Tones(z,Lettering.Values,null,ground);
                    SaveSamples(w,ground);
                }
            }
        }
        static PointF ReadPoint(BinaryReader r) {
            float x=r.ReadSingle(),y=r.ReadSingle();
            if(!(x>=0&&y>=0&&x<W&&y<H))throw new InvalidDataException();
            return new PointF(x,y);
        }
        void ReadLettering() {
            string path=Folder+".kettler";
            if(!File.Exists(path))return;
            try {
                using(var r=new BinaryReader(File.OpenRead(path))) {
                    if(r.ReadString()!=Signature)throw new InvalidDataException();
                    int count=r.ReadInt32();
                    if(count<1||count>Provinces.Count)throw new InvalidDataException();
                    for(int i=0;i<count;i++) {
                        int id=r.ReadInt32();
                        var label=new MapLabel{Text=r.ReadString(),Family=r.ReadString(),Height=r.ReadSingle(),Gap=r.ReadSingle(),
                            Tone=r.ReadInt32(),A=ReadPoint(r),C=ReadPoint(r),B=ReadPoint(r),Mask=ReadSamples(r,0,true)};
                        if(!Provinces.ContainsKey(id)||label.Mask.Keys.Any(k=>Pixels[k]!=id)||label.Text.Length>64||
                           label.Family.Length>128||!(label.Height>=5&&label.Height<=32&&label.Gap>=0&&label.Gap<=12)||
                           label.Tone<1||label.Tone>63)throw new InvalidDataException();
                        loadedLabels.Add(id,label);
                    }
                    foreach(int z in Levels) {
                        if(r.ReadInt32()!=z||!r.ReadBytes(32).SequenceEqual(MapDigest(Folder,z)))throw new InvalidDataException();
                        originalGround[z]=ReadSamples(r,z,false);
                        var expected=new HashSet<int>(loadedLabels.Values.SelectMany(n=>n.Mask.Keys).Select(k=>Reduced(k,z)));
                        if(!expected.SetEquals(originalGround[z].Keys))throw new InvalidDataException();
                    }
                    if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException();
                }
            } catch(Exception e) {
                if(!(e is IOException||e is ArgumentException||e is InvalidDataException||e is FormatException))throw;
                loadedLabels.Clear();
                foreach(var layer in originalGround)layer.Clear();
                Warnings.Add(L.T("Pominięto niezgodny plik napisów ","Ignored mismatched lettering file ")+path);
                return;
            }
            foreach(var pair in loadedLabels)Lettering.Add(pair.Key,pair.Value);
            RefreshInk();
        }
    }
}

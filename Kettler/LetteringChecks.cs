#if TEST
using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
namespace Kettler {
    static class LetteringChecks {
        static void Check(bool test,string what) {
            if(!test)throw new Exception(what);
            Console.WriteLine("OK "+what);
        }
        public static void Run(string source,string path) {
            var p=new Project(source,null);
            int id=p.FirstFree==2020?745:490;
            var n=new MapLabel{Text="ŁÓDŹ"};
            p.FitLabel(id,n);
            n.C.Y+=3;n.Draw();
            bool outside;Console.WriteLine(p.Collision(id,n,out outside));
            Check(!outside&&n.Mask.Count>40,"automatic fit, curved accented text");
            var patch=new HashSet<int>(n.Mask.Keys);
            if(id==745) {
                patch.Clear();
                for(int y=232;y<=338;y++)for(int x=402;x<466;x++)
                    if(Math.Abs(x-447+(y-240)*.315)<12)patch.Add((2688+y)*Project.W+11392+x);
            }
            var fixedGround=p.RestoreGround(id,patch);
            Check(fixedGround.Count>0&&fixedGround.Keys.All(k=>p.Pixels[k]==id),"masked restoration");
            if(id==745) {
                var dark=patch.Where(k=>p.Ground(k)>=45).ToArray();
                Check(dark.Length>200&&dark.All(k=>fixedGround.ContainsKey(k)&&fixedGround[k]<42),"SURIYE dark lettering removed, "+dark.Length+" pixels");
            }
            var empty=new Dictionary<int,byte>();
            p.SetLettering(id,n,fixedGround);
            p.Travel(false);
            Check(p.Shades.Count==0&&p.Lettering.Count==0,"undo background and text");
            p.Travel(true);
            Check(p.Lettering[id]==n,"redo");
            var levels=p.Levels;
            var expected=levels.ToDictionary(z=>z,z=>p.Tones(z,p.Lettering.Values,null,null));
            p.Export(path,Console.WriteLine);
            foreach(string file in Directory.GetFiles(Path.Combine(source,"Map"),"*.tbl"))
                if(!Path.GetFileName(file).StartsWith("lightmap"))
                    Check(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(Path.Combine(path,"Map",Path.GetFileName(file)))),"unchanged "+Path.GetFileName(file));
            var copy=new Project(path,null);
            Check(copy.Lettering[id].Text==n.Text&&copy.Lettering[id].Mask.Count==n.Mask.Count,"editable file reload");
            copy.SetLettering(id,null,empty);
            Check(n.Mask.Keys.All(k=>copy.Shade(k)==p.Ground(k))&&fixedGround.All(k=>copy.Shade(k.Key)==k.Value),"remove after reload keeps repaired background");
            copy.Travel(false);
            Check(n.Mask.Keys.All(k=>copy.Shade(k)==p.Shade(k)),"undo removal");
            var profile=EU2.Edit.FtgSupport.CreateProfile(copy.Install);
            var list=EU2.Edit.FtgSupport.ReadProvinces(copy.Install,profile);
            var adj=new EU2.Map.AdjacencyTable(copy.Install.GetInputMapFile("adjacent.tbl"),profile){Provinces=list};
            foreach(int z in levels) {
                var lm=EU2.Map.Lightmap.FromFile(z,list,adj,null,copy.Install.GetInputMapFile("lightmap"+(z+1)+".tbl"));
                lm.Profile=profile;
                var before=EU2.Map.Lightmap.FromFile(z,list,adj,null,p.Install.GetInputMapFile("lightmap"+(z+1)+".tbl"));
                before.Profile=profile;
                int errors=0,ids=0,changed=0;
                foreach(var tile in expected[z].Keys.Select(k=>new Point(k%Project.W/32*32,k/Project.W/32*32)).Distinct()) {
                    var r=new Rectangle(tile,new Size(32,32));
                    var image=lm.DecodeImage(r);var original=before.DecodeImage(r);
                    for(int i=0;i<32;i++)for(int j=0;j<32;j++) {
                        int key=(tile.Y+j)*Project.W+tile.X+i;
                        var a=image.Memory[i,j];var b=original.Memory[i,j];
                        if(a.ID!=b.ID||a.RiverID!=b.RiverID||a.Border!=b.Border)ids++;
                        byte value;
                        if(expected[z].TryGetValue(key,out value)&&a.Color!=value)errors++;
                        if(a.Color!=b.Color)changed++;
                    }
                }
                Check(errors==0&&ids==0&&changed>0,"level "+z+" changed "+changed+" tone errors "+errors+" ID/border errors "+ids);
            }
            if(id==745) {
                copy.SetLettering(id,null,empty);
                var second=path+"_NoLabel";
                copy.Export(second,Console.WriteLine);
                var onlyBackground=new Project(second,null);
                Check(!File.Exists(second+".kettler")&&onlyBackground.Lettering.Count==0,"export deleted label");
                foreach(int z in levels) {
                    var clean=p.Tones(z,new MapLabel[0],null,null);
                    Check(expected[z].Keys.All(k=>onlyBackground.Background(z,k)==(clean.ContainsKey(k)?clean[k]:p.Background(z,k))),"restored native background level "+z);
                    int scale=1<<z;
                    int ghosts=0;
                    for(int y=238;y<=332;y+=scale)for(int dx=-7;dx<=7;dx+=scale) {
                        int x=(int)Math.Round(447-(y-240)*.315)+dx;
                        int k=((2688+y)>>z)*Project.W+((11392+x)>>z);
                        if(onlyBackground.Background(z,k)>25)ghosts++;
                    }
                    Check(ghosts==0,"no SURIYE remnants at level "+z+" ("+ghosts+")");
                }
            }
        }
    }
}
#endif

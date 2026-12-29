using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
[assembly:AssemblyTitle("Kettler")]
[assembly:AssemblyProduct("Kettler")]
[assembly:AssemblyVersion("1.3.0.0")]
[assembly:AssemblyInformationalVersion("1.3 Preview")]

namespace Kettler {
    static class Program {
        [STAThread]
        static int Main(string[] args) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#if TEST
            if(args.Length>=3 && args[0]=="--check") {
                try { Check(args); return 0; }
                catch(Exception e) { Console.WriteLine(e); return 1; }
            }
#endif
            Application.Run(new Editor(args));
            return 0;
        }
#if TEST
        static void Assert(bool test,string name) {
            if(!test)throw new Exception(name);
            Console.WriteLine("OK "+name);
        }
        const string Scenario=@"Scenarios\1337 - Alternate Destinies.eeg";
        static void ExportChecks(Project p,string root) {
            string path=Path.Combine(root,"TestMap");
            int sample=p.FirstFree==2020?460:p.States.First(v=>v.Value.Owner=="BYZ"&&v.Value.City!=null).Key;
            var center=p.Center(sample);
            center.Offset(16,0);
            center=new Point(center.X/16*16,center.Y/16*16);
            if(p.FirstFree==2020) {
                var other=new Point(center.X+24,center.Y);
                int first=p.Create(sample,"PROV_Bashan",other);
                var patch=new Step{Ink=(ushort)first};
                for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++)p.Paint(patch,(other.Y+y)*Project.W+other.X+x);
                p.Finish(patch);
                Assert(first==2020,"Bashan keeps ID 2020");
            }
            int id=p.Create(sample,"PROV_Saida",center);
            int beforeStroke=p.OriginalPixels.Count;
            var stroke=new Step{Ink=(ushort)id};
            for(int y=-7;y<=7;y++)for(int x=-7;x<=7;x++)p.Paint(stroke,(center.Y+y)*Project.W+center.X+x);
            p.Finish(stroke);
            p.Travel(false);
            Assert(p.OriginalPixels.Count==beforeStroke,"brush undo");
            p.Travel(true);
            var fields=p.ScenarioFields(id);
            fields["owner"]="BYZ"; fields["control"]="BYZ"; fields["population"]="1950";
            p.UpdateScenario(id,fields);
            byte baseline=p.Shade(center.Y*Project.W+center.X);
            byte ink=(byte)(baseline<32?48:16);
            var shade=new Step{Ink=ink,Shading=true};
            for(int y=-5;y<=5;y++)for(int x=-5;x<=5;x++)p.Paint(shade,(center.Y+y)*Project.W+center.X+x);
            p.Finish(shade);
            p.Travel(false);
            Assert(p.Shade(center.Y*Project.W+center.X)==baseline,"shading undo");
            p.Travel(true);
            Point art=p.Center(461);
            byte brightness=0;
            if(sample==460) {
                p.MapFields(461,new System.Collections.Generic.Dictionary<string,string>{{"terrain","forest"}});
                var brighten=new Step{Shading=true,ShadeDelta=p.Shade(art.Y*Project.W+art.X)>50?-5:5};
                for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++)p.Paint(brighten,(art.Y+y)*Project.W+art.X+x);
                p.Finish(brighten);
                brightness=p.Shade(art.Y*Project.W+art.X);
                using(var editor=new Editor(new string[0]))editor.PrepareBorderExport(p);
                Assert(p.Undo.Peek().NewPixels!=null,"include a moved border in native export");
            }
            p.Export(path,Console.WriteLine);
            var copy=new Project(path,Scenario);
            CheckReserved(copy,id);
            if(p.FirstFree==2020)Assert(id==2021&&copy.Centers.ContainsKey(2020)&&copy.Provinces[2021].Read("name")=="PROV_Saida","Saida keeps ID 2021");
            Assert(copy.Pixels[center.Y*Project.W+center.X]==id&&copy.Pixels.SequenceEqual(p.Pixels),"new ID and marker migration");
            Assert((sample!=460||copy.ScenarioFields(460)["owner"]=="VEN")&&copy.ScenarioFields(id)["population"]=="1950","scenario reload");
            Assert(copy.Shade(center.Y*Project.W+center.X)==ink,"shading round trip");
            if(sample==460) {
                Assert(copy.Provinces[461].Read("terrain")=="forest","terrain round trip");
                Assert(copy.Shade(art.Y*Project.W+art.X)==brightness,"relative brush round trip");
                for(int i=0;i<3;i++)p.Travel(false);
            }
            string archive=Path.Combine(root,"check.eu2map");
            EU2.Edit.File.Extract(copy.Install,archive,new EU2.Edit.FileExtractOptions(3,false,false));
            var map=EU2.Edit.File.FromFile(archive);
            var layers=new System.Collections.Generic.List<EU2.Map.Lightmap>{map.Lightmap1,map.Lightmap2,map.Lightmap3};
            for(int z=3;z<=4;z++) {
                string file=Path.Combine(path,"Map","lightmap"+(z+1)+".tbl");
                if(File.Exists(file))layers.Add(EU2.Map.Lightmap.FromFile(z,map.Provinces,map.AdjacencyTable,map.IDMap,file));
            }
            foreach(var layer in layers) {
                int x=center.X>>layer.Zoom,y=center.Y>>layer.Zoom;
                var img=layer.DecodeImage(new Rectangle(x/32*32,y/32*32,32,32));
                Assert(img.Memory[x%32,y%32].ID==id,"lightmap "+layer.Zoom);
            }
            Assert(map.AdjacencyTable[id].Length>0&&map.IDGrid.MapID(center.X,center.Y,(ushort)id)>0,"adjacency and ID grid");
            Assert(map.Profile.ProvinceIDThreshold==id+2 && map.Profile.ProvinceCount>=id+2,"native profile includes the reserved ID");
            Assert(copy.Create(id,"NextProvince",center)==id+1,"next province reuses the reserved slot");
            copy.Travel(false);
            CheckReserved(copy,id);
        }
        static void CheckReserved(Project copy,int id) {
            var last=copy.Docs[Project.Database].Root.All("province").Last();
            Assert(last.Number("id")==id+1 && last.Read("terrain")=="terra_incognita" &&
                copy.FirstFree==id+1 && !copy.Provinces.ContainsKey(id+1) &&
                !copy.Centers.ContainsKey(id+1) && copy.Centers.ContainsKey(id),"unpainted final record after playable ID "+id);
        }
        static void Check(string[] args) {
            if(args[2]=="label-ui") {
                var test=new Project(args[1],null);
                foreach(bool en in new[]{false,true}){
                    L.English=en;
                    Editor.CheckLabelDialog(test,Path.Combine(args[3],en?"letter-en.png":"letter-pl.png"));
                }
                Assert(true,"lettering dialog PL / EN, drag, repair, native levels");
                return;
            }
            if(args[2]=="repair") {
                var old=new Project(args[1],null);
                int last=old.Provinces.Keys.Max();
                Assert(old.Centers.ContainsKey(last),"legacy export ends in a painted province");
                old.Export(args[3],Console.WriteLine);
                var repaired=new Project(args[3],null);
                CheckReserved(repaired,last);
                Assert(old.Pixels.SequenceEqual(repaired.Pixels),"repair keeps all IDs and border markers");
                return;
            }
            if(args[2]=="lettering") {
                LetteringChecks.Run(args[1],args[3]);
                return;
            }
            if(args[2]=="map") {
                var only=new Project(args[1],null);
                Assert(only.MapOnly&&only.Provinces.Count>0&&only.Docs.Count==1,"independent map module");
                return;
            }
            var p=new Project(args[1],args[2]=="load"&&args.Length>3?args[3]:Scenario);
            Console.WriteLine("{0} documents, {1} countries, {2} provinces, {3} warnings",p.Docs.Count,p.Countries.Count,p.Provinces.Count,p.Warnings.Count);
            foreach(string warning in p.Warnings.Take(6))Console.WriteLine(warning);
            Assert(p.Docs.All(d=>d.Value.Bytes().SequenceEqual(File.ReadAllBytes(p.Install.GetInputFile(d.Key)))),"lossless input");
            if(args[2]=="load")return;
            if(p.FirstFree!=2020){ExportChecks(p,args[2]);return;}
            var fields=p.ScenarioFields(460);
            Assert(fields["owner"]=="BYZ","owner index");
            fields["population"]="20991"; fields["fortress.level"]="4"; fields["religion"]="catholic";
            fields["owner"]="VEN"; fields["claims"]="BYZ VEN";
            p.UpdateScenario(460,fields);
            var revised=p.ScenarioFields(460);
            Assert(revised["owner"]=="VEN" && revised["control"]=="BYZ" && revised["population"]=="20991" && revised["fortress.level"]=="4" && revised["religion"]=="catholic" && p.At(460).Claims.Count==2,"city transfer and override");
            p.Travel(false);
            Assert(p.Docs.All(d=>p.Originals[d.Key]==d.Value),"exact undo");
            p.Travel(true);
            Assert(p.At(460).CityTag=="VEN","redo");
            var active=p.Docs[Project.Database];
            p.MapFields(460,new System.Collections.Generic.Dictionary<string,string>{{"gfx.center.x","100"},{"gfx.center.y","200"}});
            Assert(p.Provinces[460].PathValue("gfx.center.x")=="100"&&p.Provinces[460].PathValue("gfx.center.y")=="200","paired coordinates");
            p.Travel(false);
            Assert(p.Docs[Project.Database]==active,"province undo");
            var source=p.Countries["BYZ"].Doc;
            var treasury=new Edits();
            treasury.Set(p.Countries["BYZ"],"treasury","1001");
            p.ReplaceText(source,treasury.Result()[source.Name].Text);
            Assert(p.Countries["BYZ"].Read("treasury")=="1001","country structure");
            p.Travel(false);
            bool rejected=false;
            try {p.ReplaceText(source,source.Text+"\r\ncountry = {");}catch(InvalidDataException){rejected=true;}
            Assert(rejected&&p.Countries["BYZ"].Doc==source,"syntax failure leaves original intact");
            var capital=p.ScenarioFields(460);
            capital["capital"]="yes";
            p.UpdateScenario(460,capital);
            Assert(p.Countries["VEN"].All("city").Count(n=>n.Read("capital")=="yes")==1,"unique capital");
            p.Travel(false);
            if(args.Length>3&&args[3]=="scenario") {
                string path=Path.Combine(args[2],"TestScenario");
                p.Export(path,Console.WriteLine);
                foreach(string file in Directory.GetFiles(Path.Combine(args[1],"Map"),"*.tbl"))
                    Assert(File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(Path.Combine(path,"Map",Path.GetFileName(file)))),"untouched "+Path.GetFileName(file));
                var reloaded=new Project(path,Scenario);
                Assert(reloaded.ScenarioFields(460)["owner"]=="VEN"&&reloaded.ScenarioFields(460)["population"]=="20991","scenario only");
                return;
            }
            if(args.Length>3 && args[3]=="export")ExportChecks(p,args[2]);
            using(var editor=new Editor(new string[0]))editor.CheckView(p,args[2]);
        }
#endif
    }
}

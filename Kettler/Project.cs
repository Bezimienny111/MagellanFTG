using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using EU2.Map;

namespace Kettler {
    sealed class State {
        public string Owner="", Control="", CityTag="";
        public Node City;
        public List<string> National=new List<string>(), Claims=new List<string>(), Units=new List<string>();
        public List<Node> Overrides=new List<Node>();
        public Node Source(string key) { return Overrides.LastOrDefault(n=>n.Get(key)!=null); }
        public string Value(Node basis,string key) { return (Source(key)??basis).Read(key); }
    }

    sealed class Step {
        public string Title;
        public Dictionary<string,Document> Before,After;
        public Dictionary<int,ushort> OldPixels=new Dictionary<int,ushort>();
        public ushort Ink;
        public Dictionary<int,ushort> NewPixels;
        public bool Shading;
        public int ShadeDelta;
        public int LabelID;
        public MapLabel PreviousLabel,NextLabel;
    }

    sealed partial class Project {
        public const int W=Lightmap.BaseWidth, H=Lightmap.BaseHeight;
        public const string Database=@"Db\Map\provinces.txt";
        public readonly string Folder, Scenario;
        public bool MapOnly {get{return Scenario==null;}}
        readonly Dictionary<string,DateTime> tableTimes=new Dictionary<string,DateTime>();
        public readonly EU2.Install Install;
        public readonly ushort[] Pixels;
        public readonly Dictionary<int,ushort> OriginalPixels=new Dictionary<int,ushort>();
        public readonly Dictionary<int,byte> Shades=new Dictionary<int,byte>();
        readonly Lightmap[] relief=new Lightmap[5];
        readonly Dictionary<int,byte[]> tiles=new Dictionary<int,byte[]>();
        public byte Shade(int k) {
            byte ink;
            return visibleInk.TryGetValue(k,out ink)?ink:Ground(k);
        }
        public byte Ground(int k) {
            byte value;
            if(Shades.TryGetValue(k,out value))return value;
            return Background(0,k);
        }
        public byte Background(int zoom,int k) {
            byte value;
            if(originalGround[zoom].TryGetValue(k,out value))return value;
            if(relief[zoom]==null) {
                var profile=EU2.Edit.FtgSupport.CreateProfile(Install);
                var list=EU2.Edit.FtgSupport.ReadProvinces(Install,profile);
                var links=new AdjacencyTable(Install.GetInputMapFile("adjacent.tbl"),profile){Provinces=list};
                var layer=Lightmap.FromFile(zoom,list,links,null,Install.GetInputMapFile("lightmap"+(zoom+1)+".tbl"));
                layer.Profile=profile; layer.VolatileDecompression=true;
                relief[zoom]=layer;
            }
            int x=k%W,y=k/W,index=zoom*200000+y/32*(W/32)+x/32;
            byte[] tile;
            if(!tiles.TryGetValue(index,out tile)) {
                if(tiles.Count>=18000)tiles.Clear();
                var image=relief[zoom].DecodeImage(new Rectangle(x/32*32,y/32*32,32,32));
                tile=tiles[index]=new byte[1024];
                for(int i=0;i<1024;i++)tile[i]=image.Memory[i%32,i/32].Color;
            }
            return tile[y%32*32+x%32];
        }
        public readonly Dictionary<string,Document> Docs=new Dictionary<string,Document>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string,Document> Originals=new Dictionary<string,Document>(StringComparer.OrdinalIgnoreCase);
        public readonly Stack<Step> Undo=new Stack<Step>(), Redo=new Stack<Step>();
        public Dictionary<int,Node> Provinces;
        public readonly Dictionary<int,State> States=new Dictionary<int,State>();
        public readonly SortedDictionary<string,Node> Countries=new SortedDictionary<string,Node>();
        public readonly List<string> Warnings=new List<string>();
        readonly Dictionary<string,string> names=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<int,Point> Centers=new Dictionary<int,Point>();
        readonly Dictionary<int,Rectangle> bounds=new Dictionary<int,Rectangle>();
        public int FirstFree;
        // FTG can treat the highest defined ID as Terra Incognita. Keep our
        // unpainted final record out of the editor and reuse its slot on Create.
        Node reserved;
        static string ReservedRecord(int id,string nl) {
            return "province = { # Kettler: reserved final ID"+nl+"\tid = "+id+nl+"\tterrain = terra_incognita"+nl+"}";
        }
        static void CheckRoom(int id) {
            if(id+1>=EU2.Map.MapProfile.FtgMaximumProvinceCount)
                throw new InvalidDataException(L.T("Brak miejsca na końcowe ID techniczne. Ostatnie grywalne ID to 9998.","No room for the reserved final ID. The last playable ID is 9998."));
        }
        public Project(string folder,string scenario) {
            Folder=Path.GetFullPath(folder).TrimEnd('\\');
            Install=EU2.Install.FromPath(Folder);
            Scenario=string.IsNullOrEmpty(scenario)?null:Relative(scenario);
            Read(Database);
            if(!MapOnly)Read(Scenario);
            foreach(var name in new[]{"lightmap1.tbl","lightmap2.tbl","lightmap3.tbl","lightmap4.tbl","lightmap5.tbl","id.tbl","adjacent.tbl","idgrid.tbl","incgrid.tbl","boundbox.tbl"}) {
                string path=Install.GetInputMapFile(name);
                tableTimes[path]=File.GetLastWriteTimeUtc(path);
            }
            var csv=Install.GetInputFile(@"Localisation\English\provinces.csv");
            if(File.Exists(csv))foreach(var line in File.ReadLines(csv,Encoding.GetEncoding(1252))) {
                var parts=line.Split(';');
                if(parts.Length>1 && parts[1]!="")names[parts[0]]=parts[1];
            }
            Index();
            FirstFree=Provinces.Keys.Max()+1;
            int capacity=EU2.Edit.FtgSupport.CreateProfile(Install).ProvinceCount;
            var ids=new IDMap(Install.GetInputMapFile("id.tbl"));
            Pixels=ids.ExportBitmapBuffer(0,0,W,H);

            for(int y=0;y<H;y++)for(int x=0;x<W;) {
                int id=Pixels[y*W+x], left=x++;
                while(x<W && Pixels[y*W+x]==id)x++;
                if(id==capacity || id==capacity+1) {
                    for(int i=left;i<x;i++)Pixels[y*W+i]=(ushort)(65535-(id-capacity));
                    continue;
                }
                if(id==0)continue;
                Rectangle span=new Rectangle(left,y,x-left,1);
                bounds[id]=bounds.ContainsKey(id)?Rectangle.Union(bounds[id],span):span;
            }
            foreach(var pair in bounds) {
                if(!Provinces.ContainsKey(pair.Key))throw new InvalidDataException(L.T("Brak definicji ID ","Missing definition for ID ")+pair.Key);
                var b=pair.Value;
                Centers[pair.Key]=new Point(b.Left+b.Width/2,b.Top+b.Height/2);
            }
            ReadLettering();
        }
        string Relative(string s) {
            s=s.Replace('/','\\');
            if(Path.IsPathRooted(s)||s.Contains(":")||s.Split('\\').Contains(".."))throw new InvalidDataException(L.T("Ścieżka poza modem: ","Path outside the mod: ")+s);
            return Path.GetFullPath(Path.Combine(Folder,s)).Substring(Folder.Length+1);
        }
        Document Read(string path) {
            if(!Docs.ContainsKey(path)) {
                var file=Install.GetInputFile(path);
                if(!File.Exists(file))throw new FileNotFoundException(L.T("Brak pliku ","Missing file ")+path);
                Originals[path]=Docs[path]=Document.Load(path,file);
            }
            return Docs[path];
        }
        readonly HashSet<string> visiting=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        IEnumerable<Node> Walk(string path) {
            if(!visiting.Add(path)||visiting.Count>128)throw new InvalidDataException(L.T("Cykl include: ","Include cycle: ")+path);
            foreach(Node n in Read(path).Root.Items) {
                if(n.Key=="include") {
                    string p=Relative(n.Value);
                    if(!File.Exists(Install.GetInputFile(p)))p=Relative(Path.Combine(Path.GetDirectoryName(path),p));
                    foreach(var child in Walk(p))yield return child;
                } else yield return n;
            }
            visiting.Remove(path);
        }
        public State At(int id) {
            State s;
            if(!States.TryGetValue(id,out s))States.Add(id,s=new State());
            return s;
        }
        public string Name(int id) {
            if(!Provinces.ContainsKey(id))return "?";
            string key=Provinces[id].Read("name");
            return names.ContainsKey(key)?names[key]:key.Replace("PROV_","").Replace('_',' ');
        }
        public Rectangle Extent(int id) {
            Rectangle b;
            bounds.TryGetValue(id,out b);
            foreach(int k in OriginalPixels.Keys)if(Pixels[k]==id) {
                var cell=new Rectangle(k%W,k/W,1,1);
                b=b.IsEmpty?cell:Rectangle.Union(b,cell);
            }
            return b;
        }
        public Point Center(int id) {
            var n=Provinces[id];
            int x,y;
            if(int.TryParse(n.PathValue("gfx.city.x"),out x)&&int.TryParse(n.PathValue("gfx.city.y"),out y)&&Inside(x,y)&&Pixels[y*W+x]==id)return new Point(x,y);
            if(Centers.ContainsKey(id))return Centers[id];
            foreach(int k in OriginalPixels.Keys)if(Pixels[k]==id)return new Point(k%W,k/W);
            return Point.Empty;
        }
        public static bool Inside(int x,int y) { return x>=0 && y>=0 && x<W && y<H; }
        void Index() {
            Warnings.Clear(); States.Clear(); Countries.Clear(); visiting.Clear();
            Provinces=Docs[Database].Root.All("province").ToDictionary(n=>n.Number("id"));
            if(Provinces.Keys.Min()<0||Provinces.Keys.Max()>=10000)throw new InvalidDataException(L.T("ID poza zakresem 0–9999","ID outside the range 0–9999"));
            int last=Provinces.Keys.Max();
            reserved=Provinces[last].Raw==ReservedRecord(last,Docs[Database].NL)?Provinces[last]:null;
            if(reserved!=null)Provinces.Remove(last);
            if(MapOnly)return;
            foreach(var n in Walk(Scenario)) {
                if(n.Key=="province")At(n.Number("id")).Overrides.Add(n);
                if(n.Key!="country")continue;
                string tag=n.Read("tag").ToUpperInvariant();
                if(tag=="")continue;
                if(Countries.ContainsKey(tag))throw new InvalidDataException(L.T("Powtórzony kraj ","Duplicate country ")+tag);
                Countries.Add(tag,n);
                foreach(var field in n.Items) {
                    if(field.Key=="city"||field.Key=="tradingpost") {
                        int id=field.Number("location"); var s=At(id);
                        if(s.City!=null)Warnings.Add("Dwa miasta w "+id);
                        s.City=field; s.CityTag=tag;
                    }
                    if(field.Key=="landunit"||field.Key=="navalunit")At(field.Number("location")).Units.Add(tag+" "+field.Read("name"));
                    if(!new[]{"ownedprovinces","controlledprovinces","nationalprovinces","claimedprovinces"}.Contains(field.Key))continue;
                    foreach(var token in field.Items) {
                        int id;
                        if(!int.TryParse(token.Value,out id))continue;
                        var s=At(id);
                        switch(field.Key) {
                            case "ownedprovinces":
                                if(s.Owner!="")Warnings.Add("Podwójna własność "+id+": "+s.Owner+" / "+tag);
                                s.Owner=tag; break;
                            case "controlledprovinces":
                                if(s.Control!="")Warnings.Add("Podwójna kontrola "+id);
                                s.Control=tag; break;
                            case "nationalprovinces": s.National.Add(tag); break;
                            case "claimedprovinces": s.Claims.Add(tag); break;
                        }
                    }
                }
            }
            foreach(var pair in States) {
                if(!Provinces.ContainsKey(pair.Key))Warnings.Add("Nieznane ID "+pair.Key);
                if(pair.Value.City!=null && pair.Value.CityTag!=pair.Value.Owner)Warnings.Add("Miasto poza granicami kraju: "+pair.Key);
            }
        }
        public void Commit(string title,Edits edits) {
            var after=edits.Result();
            if(after.Count==0)return;
            var step=new Step {Title=title,After=after,Before=after.Keys.ToDictionary(k=>k,k=>Docs[k])};
            try { Apply(step,true); }
            catch { Apply(step,false); throw; }
            Undo.Push(step); Redo.Clear();
        }
        public void Paint(Step stroke,int key) {
            if(stroke.Shading) {
                // A slow stroke must not brighten a pixel repeatedly.
                if(stroke.OldPixels.ContainsKey(key))return;
                byte previous=Ground(key);
                byte tone=stroke.ShadeDelta==0?(byte)stroke.Ink:(byte)Math.Max(0,Math.Min(63,previous+stroke.ShadeDelta));
                if(previous==tone)return;
                stroke.OldPixels[key]=Shades.ContainsKey(key)?Shades[key]:(ushort)255;
                if(stroke.ShadeDelta!=0) {
                    if(stroke.NewPixels==null)stroke.NewPixels=new Dictionary<int,ushort>();
                    stroke.NewPixels[key]=tone;
                }
                Shades[key]=tone;return;
            }
            if(Pixels[key]==stroke.Ink)return;
            stroke.OldPixels[key]=Pixels[key];
            SetPixel(key,stroke.Ink);
        }
        public void CommitShape(Dictionary<int,ushort> pixels,string title) {
            if(pixels.Count==0)return;
            var step=new Step{Title=title+" • "+pixels.Count+" px",NewPixels=new Dictionary<int,ushort>(pixels)};
            foreach(var pair in pixels)step.OldPixels.Add(pair.Key,Pixels[pair.Key]);
            Apply(step,true);
            Undo.Push(step); Redo.Clear();
        }
        void SetPixel(int k,ushort v) {
            if(!OriginalPixels.ContainsKey(k))OriginalPixels[k]=Pixels[k];
            Pixels[k]=v;
            if(OriginalPixels[k]==v)OriginalPixels.Remove(k);
        }
        public void Finish(Step stroke) {
            if(stroke.OldPixels.Count==0)return;
            if(stroke.Shading)RefreshInk();
            stroke.Title="Granice • ID "+stroke.Ink+" • "+stroke.OldPixels.Count+" px";
            if(stroke.Shading)stroke.Title="Cieniowanie • "+(stroke.ShadeDelta==0?stroke.Ink.ToString():stroke.ShadeDelta.ToString("+0;-0"))+" • "+stroke.OldPixels.Count+" px";
            Undo.Push(stroke); Redo.Clear();
        }
        void Apply(Step step,bool forward) {
            if(step.After!=null) {
                foreach(var pair in forward?step.After:step.Before)Docs[pair.Key]=pair.Value;
                Index();
            }
            foreach(var pair in step.OldPixels) {
                ushort value=!forward?pair.Value:step.NewPixels==null?step.Ink:step.NewPixels[pair.Key];
                if(!step.Shading)SetPixel(pair.Key,value);
                else if(value==255)Shades.Remove(pair.Key);
                else Shades[pair.Key]=(byte)value;
            }
            if(step.LabelID>0) {
                var label=forward?step.NextLabel:step.PreviousLabel;
                if(label==null)Lettering.Remove(step.LabelID);
                else Lettering[step.LabelID]=label;
            }
            if(step.Shading)RefreshInk();
        }
        public void Travel(bool forward) {
            var source=forward?Redo:Undo;
            if(source.Count==0)return;
            Apply(source.Peek(),forward);
            (forward?Undo:Redo).Push(source.Pop());
        }
        public static string Safe(string value,bool quoted) {
            if(value=="")return "";
            if(quoted && value.IndexOfAny(new[]{'"','\r','\n','\0',';'})<0)return "\""+value+"\"";
            if(!quoted && Regex.IsMatch(value,@"^[\w.-]+$"))return value;
            throw new InvalidDataException(L.T("Nieprawidłowa wartość: ","Invalid value: ")+value);
        }
        public void MapFields(int id,Dictionary<string,string> fields) {
            var changes=new Edits(); var province=Provinces[id];
            foreach(string k in new[]{"city","army","port","manufactory","center"}) {
                string x="gfx."+k+".x",y="gfx."+k+".y";
                if(province.PathValue(x)=="" && province.PathValue(y)=="" && fields.ContainsKey(x)&&fields.ContainsKey(y)
                    && (fields[x]!=""||fields[y]!="")) {
                    if(fields[x]==""||fields[y]==""||!Inside(int.Parse(fields[x]),int.Parse(fields[y])))throw new InvalidDataException(L.T("Podaj obie współrzędne ","Provide both map coordinates for ")+k+L.T(" na mapie.","."));
                }
            }
            foreach(var p in fields) {
                if(p.Value==province.PathValue(p.Key))continue;
                if(p.Value!="" && ("income manpower sea_adjacency value cot_modifier colonization_difficulty".Split(' ').Contains(p.Key)||p.Key.StartsWith("gfx."))) {
                    int number=int.Parse(p.Value);
                    if(p.Key=="sea_adjacency" && number!=0 && !Provinces.ContainsKey(number))throw new InvalidDataException(L.T("Brak strefy morskiej","Sea zone missing"));
                    if(p.Key.StartsWith("gfx.") && (number<0||number>=(p.Key.EndsWith(".x")?W:H)))throw new InvalidDataException(L.T("Pozycja poza mapą","Position outside map"));
                }
                changes.Set(province,p.Key,Safe(p.Value,"name city_name region area continent".Split(' ').Contains(p.Key)));
            }
            Commit("Mapa • "+id,changes);
        }
        public int Create(int source,string name,Point center) {
            int id=Provinces.Keys.Max()+1;
            CheckRoom(id);
            if(string.IsNullOrWhiteSpace(name))throw new InvalidDataException(L.T("Wymagana nazwa prowincji","A province name is required"));
            var n=Provinces[source];
            var body=new StringBuilder("province = { id = "+id+" name = "+Safe(name,true));
            foreach(string k in "continent region area type sea_adjacency terrain climate religion culture manpower income goods".Split(' '))
                if(n.Get(k)!=null)body.Append(" "+n.Get(k).Raw);
            body.Append(" gfx = {");
            foreach(var key in new[]{"city","army","manufactory","center"})body.Append(" "+key+" = { x = "+center.X+" y = "+center.Y+" }");
            body.Append(" } }");
            var changes=new Edits();
            if(reserved!=null && reserved.Number("id")==id)changes.Replace(reserved,body.ToString());
            else changes.Add(Docs[Database].Root,body.ToString());
            Commit("Nowa prowincja • "+id,changes);
            return id;
        }
    }
}

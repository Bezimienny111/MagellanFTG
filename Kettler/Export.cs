using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Text;
using System.Text.RegularExpressions;
using EU2.Map;
using EU2.Map.Codec;
using EU2.Data;
using MapFile=EU2.Edit.File;

namespace Kettler {
    sealed partial class Project {
        public IEnumerable<Document> Changed { get { return Docs.Values.Where(d=>d!=Originals[d.Name]); } }
        public string Report() {
            var b=new StringBuilder();
            b.AppendLine(L.T("Zmienione piksele: ","Changed pixels: ")+OriginalPixels.Count+L.T("     •     Pliki tekstowe: ","     •     Text files: ")+Changed.Count());
            foreach(string warning in Warnings)b.AppendLine("! "+L.History(warning));
            foreach(var step in Undo.Reverse())b.AppendLine("• "+L.History(step.Title));
            foreach(var d in Changed) {
                b.AppendLine("\r\n"+d.Name);
                var a=Originals[d.Name].Text.Replace("\r","").Split('\n');
                var c=d.Text.Replace("\r","").Split('\n');
                int i=0,j=0;
                while(i<a.Length||j<c.Length) {
                    if(i<a.Length && j<c.Length && a[i]==c[j]) {i++;j++;continue;}
                    if(i<a.Length && j<c.Length) {
                        int old=Array.IndexOf(a,c[j],i,Math.Min(40,a.Length-i));
                        int next=Array.IndexOf(c,a[i],j,Math.Min(40,c.Length-j));
                        if(next>=0 && (old<0||next-j<=old-i)){b.AppendLine("+ "+c[j++]);continue;}
                        if(old>=0){b.AppendLine("- "+a[i++]);continue;}
                    }
                    if(i<a.Length)b.AppendLine("- "+a[i++]);
                    if(j<c.Length)b.AppendLine("+ "+c[j++]);
                }
            }
            return b.ToString();
        }
        static void CopyTree(string from,string to) {
            Directory.CreateDirectory(to);
            foreach(var info in new DirectoryInfo(from).EnumerateFileSystemInfos()) {
                if((info.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("Łącze w modzie: ","Link inside mod: ")+info.FullName);
                string target=Path.Combine(to,info.Name);
                if(info is DirectoryInfo) {
                    if(new[]{".git",".github","Work Folder","Logs","Screenshots","Save Games"}.Contains(info.Name,StringComparer.OrdinalIgnoreCase))continue;
                    CopyTree(info.FullName,target);
                } else File.Copy(info.FullName,target);
            }
        }
        public void Export(string output,Action<string> progress) {
            string target=Path.GetFullPath(output).TrimEnd('\\');
            string parent=Path.GetDirectoryName(target), name=Path.GetFileName(target);
            if(!Regex.IsMatch(name,@"^[A-Za-z0-9_-]+$")||Directory.Exists(target)||File.Exists(target)||
                target.StartsWith(Folder+"\\",StringComparison.OrdinalIgnoreCase))
                throw new IOException(L.T("Użyj nowego folderu poza źródłem. Nazwa może zawierać litery ASCII, cyfry, - oraz _.","Choose a new folder outside the source. Use ASCII letters, digits, hyphens and underscores."));
            string descriptor=Path.Combine(parent,"mod_"+name+".txt");
            if(Lettering.Count>0&&File.Exists(target+".kettler"))throw new IOException(target+".kettler");
            foreach(var pair in Lettering)
                if(pair.Value.Mask.Keys.Any(k=>Pixels[k]!=pair.Key))
                    throw new InvalidDataException(L.T("Po zmianie granic popraw napis dla ID ","After changing borders, adjust the label for ID ")+pair.Key);
            if(File.Exists(descriptor))throw new IOException(L.T("Istnieje już ","Already exists: ")+descriptor);
            string staging=Path.Combine(parent,".kettler-"+Guid.NewGuid().ToString("N"));
            foreach(var pair in tableTimes)if(File.GetLastWriteTimeUtc(pair.Key)!=pair.Value)
                throw new IOException(L.T("Mapa zmieniła się na dysku: ","Map changed on disk: ")+pair.Key+L.T(". Wczytaj ponownie projekt.",". Reload the project."));
            foreach(var doc in Originals.Values)
                if(!File.ReadAllBytes(Install.GetInputFile(doc.Name)).SequenceEqual(doc.Bytes()))
                    throw new IOException(L.T("Plik zmienił się na dysku: ","File changed on disk: ")+doc.Name+L.T(". Otwórz ponownie projekt.",". Reopen the project."));
            bool geometry=OriginalPixels.Count>0;
            foreach(int id in Provinces.Keys.Where(i=>i>=FirstFree))
                if(!OriginalPixels.Keys.Any(k=>Pixels[k]==id))throw new InvalidDataException(L.T("Namaluj obszar nowej prowincji ","Paint the area for new province ")+id);
            if(Centers.Keys.Any(key=>!Provinces.ContainsKey(key)))throw new InvalidDataException(L.T("Usunięto definicję prowincji istniejącej na mapie.","A province on the map has lost its definition."));
            if(geometry)foreach(int id in OriginalPixels.Values.Distinct())
                if(id>0&&id<FirstFree&&Array.IndexOf(Pixels,(ushort)id)<0)throw new InvalidDataException(L.T("Zniknął cały obszar ID ","All pixels removed for ID ")+id);
            // Use the same definition list for the native tables and the text
            // file. Opening id.tbl alone also lets an old export be repaired.
            var database=Docs[Database];
            int last=Provinces.Keys.Max();
            if(reserved==null && (geometry||MapOnly) &&
                (Centers.ContainsKey(last)||OriginalPixels.Keys.Any(k=>Pixels[k]==last))) {
                CheckRoom(last);
                var edits=new Edits();
                edits.Add(database.Root,ReservedRecord(last+1,database.NL));
                database=edits.Result()[Database];
            }
            progress(L.T("Kopiowanie moda…","Copying mod…"));
            CopyTree(Folder,staging);
            foreach(string sub in new[]{"Logs","Screenshots",@"Scenarios\Save Games"})Directory.CreateDirectory(Path.Combine(staging,sub));
            if(geometry||Shades.Count>0||LetteringChanged||database!=Docs[Database])WriteMap(staging,progress,database);
            if(Lettering.Count>0)SaveLettering(staging);
            var files=Docs.Values.Select(d=>d.Name==Database?database:d)
                .Where(d=>d!=Originals[d.Name]||!File.Exists(Path.Combine(Folder,d.Name))).ToList();
            foreach(var doc in files) {
                string path=Path.Combine(staging,doc.Name);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllBytes(path,doc.Bytes());
            }
            progress(L.T("Sprawdzanie plików…","Verifying files…"));
            string localization=@"Localisation\English\provinces.csv";
            var fresh=Provinces.Where(q=>q.Key>=FirstFree).Select(q=>q.Value.Read("name")).Where(n=>n!=""&&!names.ContainsKey(n)).Distinct().ToList();
            if(fresh.Count>0 && File.Exists(Install.GetInputFile(localization))) {
                string path=Path.Combine(staging,localization);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var enc=Encoding.GetEncoding(1252,EncoderFallback.ExceptionFallback,DecoderFallback.ExceptionFallback);
                string csv=File.ReadAllText(Install.GetInputFile(localization),enc);
                int eof=csv.LastIndexOf("#EOF",StringComparison.OrdinalIgnoreCase);
                string rows=string.Join("",fresh.Select(n=>n+";"+n.Replace("PROV_","").Replace('_',' ')+";\r\n"));
                File.WriteAllText(path,eof<0?csv+"\r\n"+rows:csv.Insert(eof,rows),enc);
            }
            foreach(var doc in files) {
                string path=Path.Combine(staging,doc.Name);
                if(!File.ReadAllBytes(path).SequenceEqual(doc.Bytes()))throw new IOException(L.T("Błąd zapisu ","Write failed: ")+doc.Name);
            }
            string original=Path.Combine(Path.GetDirectoryName(Folder),"mod_"+Path.GetFileName(Folder)+".txt");
            string meta="mod = { name = \"Kettler "+name+"\" dir = \""+name+"\" font = { \"classic\" \"modern\" } style = { \"classic\" \"enhanced\" \"Glory\" } language = { \"english\" } }";
            var encoding=Encoding.GetEncoding(1252);
            if(File.Exists(original)) {
                var d=Document.Load("mod",original);
                var mod=d.Root.Get("mod");
                if(mod!=null) {
                    var e=new Edits();
                    e.Set(mod,"name",Safe("Kettler "+name,true)); e.Set(mod,"dir",Safe(name,true));
                    meta=e.Result()["mod"].Text; encoding=d.Codec;
                }
            }
            string tempDescriptor=staging+".tmp";
            File.WriteAllText(tempDescriptor,meta,encoding);
            Directory.Move(staging,target);
            bool moved=false;
            try {
                if(Lettering.Count>0){File.Move(staging+".kettler",target+".kettler");moved=true;}
                File.Move(tempDescriptor,descriptor);
            } catch {
                if(moved)File.Move(target+".kettler",staging+".kettler");
                Directory.Move(target,staging);throw;
            }
        }

        // Recreate scanlines from the edited raster. The two marker values move
        // with capacity and must never turn into newly assigned province IDs.
        IDMap NativeIDs(MapProfile profile) {
            using(var m=new MemoryStream())using(var w=new BinaryWriter(m)) {
                var offsets=new int[H]; int count=0;
                m.Position=(H+1)*4;
                for(int y=0;y<H;y++) {
                    offsets[y]=count;
                    for(int x=0;x<W;) {
                        ushort id=Pixels[y*W+x];
                        w.Write((short)x); w.Write(id==65535?profile.BorderID:id==65534?profile.BorderOutlineID:id);
                        count++; x++;
                        while(x<W && Pixels[y*W+x]==id)x++;
                    }
                    w.Write((short)W); w.Write((ushort)0); count++;
                }
                m.Position=0; w.Write(count); foreach(int n in offsets)w.Write(n);
                m.Position=0;
                return new IDMap(new BinaryReader(m)){Profile=profile};
            }
        }
        static int Pair(int a,int b) { return Math.Min(a,b)*10000+Math.Max(a,b); }
        static IEnumerable<int> Around(int k) {
            yield return k%W==0?k+W-1:k-1;
            yield return k%W==W-1?k-W+1:k+1;
            if(k>=W)yield return k-W;
            if(k<W*(H-1))yield return k+W;
        }
        ushort Old(int key) { ushort id; return OriginalPixels.TryGetValue(key,out id)?id:Pixels[key]; }
        // Only change contacts that have actually appeared or disappeared.
        // Keep hand-authored connections and the river suffix order elsewhere.
        void Contacts(MapFile map) {
            var lost=new HashSet<int>(); var gained=new HashSet<int>();
            foreach(var k in OriginalPixels.Keys)foreach(int j in Around(k)) {
                int a=Old(k),b=Old(j);
                if(a>0 && b>0 && a!=b && a<10000 && b<10000)lost.Add(Pair(a,b));
                a=Pixels[k]; b=Pixels[j];
                if(a>0 && b>0 && a!=b && a<10000 && b<10000)gained.Add(Pair(a,b));
            }
            lost.ExceptWith(gained);
            for(int y=0;y<H && lost.Count>0;y++)for(int x=0;x<W;x++) {
                int k=y*W+x, id=Pixels[k];
                if(id==0||id>=10000)continue;
                int right=Pixels[x==W-1?k-W+1:k+1];
                if(id!=right)lost.Remove(Pair(id,right));
                if(y>0 && id!=Pixels[k-W])lost.Remove(Pair(id,Pixels[k-W]));
            }
            foreach(int pair in lost.Concat(gained)) {
                int one=pair/10000,two=pair%10000;
                foreach(int a in new[]{one,two}) {
                    int b=one+two-a;
                    var row=(map.AdjacencyTable[a]??new Adjacent[0]).ToList();
                    if(lost.Contains(pair))row.RemoveAll(n=>n.ID==b && n.Type==AdjacencyType.Normal);
                    else if(!row.Any(n=>n.ID==b))row.Add(new Adjacent((ushort)b,AdjacencyType.Normal));
                    map.AdjacencyTable[a]=row.OrderBy(n=>map.Provinces[n.ID].IsRiver()).ToArray();
                }
            }
        }

        void Grids(MapFile map) {
            byte[] data;
            using(var m=new MemoryStream()){map.IDGrid.WriteTo(m);data=m.ToArray();}
            var cells=new HashSet<int>();
            var additions=new HashSet<int>();
            foreach(int k in OriginalPixels.Keys) {
                int x=k%W,y=k/W,id=Pixels[k];
                for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                    int xx=(x+dx*256+W)%W, yy=y+dy*256;
                    if(yy>=0&&yy<H)additions.Add(((xx/2048)*map.IDGrid.Height+yy/2048)*10000+id);
                }
                cells.Add(y/32*(W/32)+x/32);
            }
            foreach(int code in additions.OrderBy(c=>c)) {
                int start=(code/10000)*1024,slot=-1,id=code%10000;
                for(int i=1;i<256;i++) {
                    int offset=start+i*4,n=BitConverter.ToInt32(data,offset);
                    if(n==id){slot=offset;break;}
                    if(n==0&&slot<0)slot=offset;
                }
                if(slot<0)throw new InvalidDataException(L.T("Ponad 255 ID w regionie 2048 × 2048.","Over 255 IDs in a 2048 × 2048 region."));
                Buffer.BlockCopy(BitConverter.GetBytes(id),0,data,slot,4);
            }
            using(var r=new BinaryReader(new MemoryStream(data)))map.IDGrid=new IDGrid(r);
            var update=new HashSet<int>();
            foreach(int c in cells)for(int dx=-2;dx<=2;dx++)for(int dy=-2;dy<=2;dy++) {
                int y=c/(W/32)+dy;
                if(y>=0&&y<H/32)update.Add(y*(W/32)+(c%(W/32)+dx+W/32)%(W/32));
            }
            foreach(int c in update) {
                int x=c%(W/32)*32,y=c/(W/32)*32;
                var distances=new Dictionary<ushort,int>();
                for(int dy=-32;dy<=32;dy++)for(int dx=-32;dx<=32;dx++) {
                    if(y+dy<0||y+dy>=H)continue;
                    ushort id=Pixels[(y+dy)*W+(x+dx+W)%W];
                    if(id==0||id>=10000||map.Provinces[id].IsRiver())continue;
                    int d=dx*dx+dy*dy,old;
                    if(!distances.TryGetValue(id,out old)||old>d)distances[id]=d;
                }
                var item=new IncognitaGridItem(true); int i=0;
                foreach(var p in distances.OrderBy(v=>v.Value).Take(4)) {
                    byte local=map.IDGrid.MapID(x,y,p.Key);
                    item[i++]=new IDWeight{ID=local,Weight=(byte)Math.Min(255,Math.Sqrt(p.Value)*8)};
                }
                if(i==0)item[0]=new IDWeight{ID=0,Weight=0};
                map.IncognitaGrid[x/32,y/32]=item;
            }
        }
        // The normal terrain encoder tolerates small differences that can
        // erase thin serifs. Store exact samples on lettering blocks.
        static EU2.Map.Codec.Node ExactNode(Pixel[,] pixels,int x,int y,int level) {
            if(level==0)return new EU2.Map.Codec.Node(pixels[x,y],0);
            int half=1<<(level-1);
            return new EU2.Map.Codec.Node(false,level){
                TopLeftChild=ExactNode(pixels,x,y,level-1),
                TopRightChild=ExactNode(pixels,x+half,y,level-1),
                BottomLeftChild=ExactNode(pixels,x,y+half,level-1),
                BottomRightChild=ExactNode(pixels,x+half,y+half,level-1)};
        }
        void WriteMap(string stage,Action<string> progress,Document database) {
            progress(L.T("Odczyt warstw Magellana…","Reading Magellan layers…"));
            var archive=Path.Combine(stage,".kettler-"+Guid.NewGuid().ToString("N")+".eu2map");
            MapFile.Extract(Install,archive,new EU2.Edit.FileExtractOptions(3,false,false));
            var map=MapFile.FromFile(archive);
            File.Delete(archive);
            var layers=new List<Lightmap>{map.Lightmap1,map.Lightmap2,map.Lightmap3};
            for(int zoom=3;zoom<=4;zoom++) {
                string path=Path.Combine(stage,"Map","lightmap"+(zoom+1)+".tbl");
                if(!File.Exists(path))continue;
                var extra=Lightmap.FromFile(zoom,map.Provinces,map.AdjacencyTable,map.IDMap,path);
                extra.Profile=map.Profile;
                layers.Add(extra);
            }
            var profile=map.Profile.Snapshot();
            ProvinceList list;
            using(var input=new MemoryStream(database.Bytes()))list=ProvinceList.FromFtg(input,profile);
            var ids=NativeIDs(profile);
            var boxes=ids.CalculateBoundBoxes();
            var changed=new HashSet<ushort>(OriginalPixels.Values);
            foreach(var key in OriginalPixels.Keys) {
                changed.Add(Pixels[key]);
                foreach(int j in Around(key))changed.Add(Pixels[j]);
            }
            // Decode with old adjacency references before updating neighbour lists.
            foreach(var layer in layers) {
                int scale=1<<layer.Zoom;
                var areas=new List<Rectangle>();
                foreach(var id in changed.Where(v=>v>0 && v<10000)) {
                    var b=boxes[id].Box;
                    if(b.Width<=0||b.Height<=0)continue;
                    areas.Add(new Rectangle(b.X/scale,b.Y/scale,b.Width/scale+1,Math.Min(layer.Size.Height-b.Y/scale,b.Height/scale+1)));
                }
                foreach(int index in layer.GetBlockIndexes(areas.ToArray()))
                    if(index>=0&&index<layer.BlockCount)layer[index]=layer.GetDecompressedBlock(index);
            }
            progress(L.T("Aktualizowanie granic i sąsiadów…","Updating borders and neighbours…"));
            if(OriginalPixels.Count>0||database!=Docs[Database]) {
                map.Provinces=list; map.IDMap=ids;
            }
            if(OriginalPixels.Count>0) {
                Contacts(map);
                foreach(ushort id in changed.Where(v=>v>0&&v<10000))map.BoundBoxes[id]=boxes[id];
                Grids(map);
            }
            foreach(var layer in layers) {
                layer.Attach(map.Provinces,map.AdjacencyTable,map.IDMap);
                layer.Profile=map.Profile;
                progress(L.T("Kodowanie mapy • ","Encoding map • ")+(layer.Zoom+1)+" / "+layers.Count);
                int scale=1<<layer.Zoom;
                var tiles=new Dictionary<int,HashSet<int>>();
                foreach(var key in OriginalPixels.Keys) {
                    int x=(key%W)/scale,y=(key/W)/scale;
                    for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++) {
                        int xx=(x+dx+W/scale)%(W/scale),yy=y+dy;
                        if(yy<0||yy>=H/scale)continue;
                        int index=yy/32*layer.SizeBlocks.Width+xx/32;
                        if(!tiles.ContainsKey(index))tiles[index]=new HashSet<int>();
                        tiles[index].Add(yy*W+xx);
                    }
                }
                var shading=new Dictionary<int,Dictionary<int,byte>>();
                var tones=Tones(layer.Zoom,Lettering.Values,null,null);
                foreach(var pair in tones) {
                    int x=pair.Key%W,y=pair.Key/W;
                    int index=y/32*layer.SizeBlocks.Width+x/32;
                    // A change on an edge affects interpolated shadows to its left and above.
                    for(int dx=0;dx<=(x%32==0?1:0);dx++)for(int dy=0;dy<=(y%32==0&&y>0?1:0);dy++) {
                        int w=layer.SizeBlocks.Width;
                        int adjacent=(y/32-dy)*w+(x/32-dx+w)%w;
                        if(!tiles.ContainsKey(adjacent))tiles[adjacent]=new HashSet<int>();
                    }
                    if(!shading.ContainsKey(index))shading[index]=new Dictionary<int,byte>();
                    shading[index][y%32*32+x%32]=pair.Value;
                }
                var exact=new Dictionary<int,MapBlock>();
                foreach(var tile in tiles.OrderBy(t=>t.Key)) {
                    int left=tile.Key%layer.SizeBlocks.Width*32,top=tile.Key/layer.SizeBlocks.Width*32;
                    var image=layer.DecodeImage(new Rectangle(left,top,32,32));
                    foreach(int pos in tile.Value) {
                        int x=pos%W,y=pos/W,k=y*scale*W+x*scale;
                        ushort id=Pixels[k];
                        if(id>=10000)continue;
                        bool border=Pixels[k-(x==0?scale-W:scale)]!=id || Pixels[k+(x+1==W/scale?scale-W:scale)]!=id ||
                            (y>0 && Pixels[k-W*scale]!=id) || (y+1<H/scale&&Pixels[k+W*scale]!=id);
                        var old=image.Memory[x-left,y-top];
                        image.Memory[x-left,y-top]=new Pixel(old.Color,id,0,(byte)(border?2:0));
                    }
                    if(shading.ContainsKey(tile.Key))foreach(var pair in shading[tile.Key])
                        image.Memory[pair.Key%32,pair.Key/32].Color=pair.Value;
                    if(tones.Count>0&&(shading.ContainsKey(tile.Key)||tile.Value.Count==0))
                        exact[tile.Key]=new MapBlock(ExactNode(image.Memory,0,0,5));
                    else layer.EncodeImage(image);
                }
                foreach(var block in exact)layer[block.Key]=block.Value;
            }
            bool native=OriginalPixels.Count>0||database!=Docs[Database];
            if(native)map.Inject(EU2.Install.FromPath(stage));
            foreach(var layer in layers.Skip(native?3:0)) {
                string path=Path.Combine(stage,"Map","lightmap"+(layer.Zoom+1)+".tbl");
                using(var stream=File.Create(path))layer.WriteTo(stream);
            }
            // Block offsets occupy three bytes. Reject an oversized data
            // section before publishing a copy with wrapped offsets.
            foreach(var layer in layers) {
                var file=new FileInfo(Path.Combine(stage,"Map","lightmap"+(layer.Zoom+1)+".tbl"));
                if(file.Length-3L*layer.BlockCount-4>0xffffff)
                    throw new InvalidDataException(file.Name+L.T(" przekracza zakres 24-bitowych przesunięć FTG. Zmniejsz obszar zmian."," exceeds FTG's 24-bit offset range. Reduce the edited area."));
            }
            var check=new IDMap(Path.Combine(stage,@"Map\id.tbl"));
            foreach(var key in OriginalPixels.Keys)
                if(check[key%W,key/W]!=Pixels[key])throw new InvalidDataException(L.T("Niezgodne ID po zapisie mapy.","ID mismatch after saving the map."));
        }
    }
}

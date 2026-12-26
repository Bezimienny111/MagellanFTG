using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Kettler {
    sealed partial class Editor {
        void Section(string title) {
            var label=LabelOf(L.Word(title),320);label.Font=Bold;label.ForeColor=Sea;
            Add(form,label,16,row+3,312,29);row+=36;
        }
        void Note(string text) {
            var label=LabelOf(text,315);
            label.Font=new Font("Segoe UI",8.5f);
            int h=TextRenderer.MeasureText(text,label.Font,new Size(314,1000),TextFormatFlags.WordBreak).Height+10;
            Add(form,label,16,row,318,h);row+=h;
        }
        void Field(string key,string title,string value,IEnumerable<string> options=null) {
            Control input;
            if(options==null)input=new TextBox{BorderStyle=BorderStyle.FixedSingle};
            else {
                var combo=new ComboBox {FlatStyle=FlatStyle.Flat,AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems};
                combo.Items.AddRange(options.Distinct().OrderBy(x=>x).ToArray());input=combo;
            }
            Add(form,LabelOf(L.Word(title),126),16,row,132,26);
            Add(form,input,151,row,179,26);
            input.Text=value;fields[key]=input;initial[key]=value.Trim();row+=33;
        }
        void Tabs() {
            while(tabs.Controls.Count>0)tabs.Controls[0].Dispose();
            tabs.Height=48;
            if(mapMode) {
                var home=ActionButton(page==AppearancePage?
                    (p.MapOnly?L.T("Cała mapa","Fit world"):L.T("‹  Scenariusz","‹  Scenario")):
                    L.T("‹  Wygląd prowincji","‹  Appearance"),188,()=>{
                    if(page!=AppearancePage)OpenAppearance();else if(!p.MapOnly)Switch(false);else atlas.Fit();
                });
                home.Name="Back";home.BackColor=Sea;
                Add(tabs,home,15,4,183,34);
                var frame=ActionButton(L.T("Przybliż","Zoom to fit"),130,()=>{atlas.FrameSelected();atlas.Focus();});
                frame.BackColor=Paper;frame.ForeColor=Navy;
                frame.FlatAppearance.MouseOverBackColor=Color.FromArgb(218,237,235);
                Add(tabs,frame,203,4,132,34);
                return;
            }
            var appearance=new ProvinceAction(0,L.T("Edytuj wygląd prowincji","Edit province appearance"),
                L.T("Kształt, teren, cieniowanie i obiekty","Shape, terrain, shading and objects"),true){Name="Appearance"};
            appearance.Click+=(s,e)=>Guard(OpenAppearance);
            Add(tabs,appearance,15,2,320,58);
            tabs.Height=110;
            string[] names=new[]{"Prowincja","Miasto","Źródła"};
            for(int i=0;i<names.Length;i++) {
                int n=i;
                var tab=ActionButton(L.Word(names[i]),110,()=>{
                    if(page==n)return;
                    ChangeView(n,!mapMode||n==0?0:n==1?Atlas.BorderTool:2);
                });
                tab.BackColor=page==i?Color.FromArgb(216,239,235):Color.White;
                tab.ForeColor=page==i?Sea:Navy;
                tab.FlatAppearance.MouseOverBackColor=Color.FromArgb(222,239,238);
                Add(tabs,tab,14+112*i,69,110,33);
            }
        }
        void ToolButton(int next,string name,int x,int w) {
            var button=ActionButton(L.Word(name),w,()=>{
                if(next!=atlas.Tool)ChangeView(page,next);
                atlas.Focus();
            });
            bool active=atlas.Tool==next;
            button.BackColor=active?Sea:Color.FromArgb(228,235,237);
            button.ForeColor=active?Color.White:Navy;
            button.FlatAppearance.MouseOverBackColor=active?Sea:Color.FromArgb(211,228,228);
            Add(form,button,x,row,w,33);
        }
        void BrushControls() {
            int tool=atlas.Tool;
            if(tool==7){ShadingControls();return;}
            Section(L.T("KSZTAŁT I GRANICE","SHAPE AND BORDERS"));
            ToolButton(8,"Przesuń granicę",16,152);ToolButton(1,L.T("Powiększ pędzlem","Extend with brush"),174,154);row+=39;
            ToolButton(9,"Linia",16,152);ToolButton(10,"Wielokąt",174,154);row+=45;
            if(tool==8) {
                Note(L.T("1. Przeciągnij biały punkt lub dowolne miejsce na wspólnej granicy.\r\n\r\n2. Przesuwaj białe punkty, aby dopracować kształt.\r\n\r\n3. Sprawdź obszar w paski i kliknij Zastosuj.",
                    "1. Drag a white dot or any point on a shared border.\r\n\r\n2. Move the white handles to refine the shape.\r\n\r\n3. Check the striped area and click Apply."));
                SizeInput(true);
            } else {
                if(tool==1)Note(L.T("Przeciągnij pędzel, aby powiększyć zaznaczoną prowincję. Ctrl + klik pobiera inne ID.",
                    "Drag to extend the selected province. Ctrl + click to sample another ID."));
                if(tool==9||tool==10)Note(tool==9?
                    L.T("Klikaj kolejne punkty linii. Przeciągnij dowolny punkt, aby zmienić jej przebieg.",
                        "Click to place line points. Drag any point to adjust the path."):
                    L.T("Zaznacz co najmniej trzy wierzchołki. Obszar w środku otrzyma wybrane ID. Przeciągaj punkty, aby poprawić kształt.",
                        "Place at least three vertices. The area inside receives the selected ID. Drag the points to refine the shape."));
                if(tool!=10) {
                    Section(L.T("USTAWIENIA PĘDZLA","BRUSH SETTINGS")); SizeInput(false);
                    var square=Toggle(L.T("Kwadratowy pędzel","Square brush"),atlas.Square,v=>{atlas.Square=v;atlas.Preview();});
                    square.ForeColor=Navy;Add(form,square,16,row,300,26);row+=32;
                }
                var mask=Toggle(L.T("Tylko ID pod pierwszym punktem","Only the ID under the first point"),atlas.Restrict,v=>{atlas.Restrict=v;atlas.Preview();});
                mask.ForeColor=Navy;Add(form,mask,16,row,315,27);row+=33;
            }
            if(atlas.IsShape) {
                Section(L.T("PODGLĄD","PREVIEW"));
                previewLabel=LabelOf("",314);
                Add(form,previewLabel,16,row,315,42);row+=50;
                previewOK=ActionButton(L.T("Zastosuj   Enter","Apply   Enter"),161,atlas.CommitDraft);
                previewOK.BackColor=Sea;
                previewCancel=ActionButton(L.T("Anuluj   Esc","Cancel   Esc"),140,atlas.CancelDraft);
                Add(form,previewOK,16,row,162,36); Add(form,previewCancel,185,row,143,36);row+=47;
                PreviewState();
                if(tool!=8)Note(L.T("Shift + klik dodaje punkt na odcinku. Alt + klik usuwa punkt. Backspace usuwa ostatni.","Shift + click inserts a point. Alt + click removes a point. Backspace removes the last."));
            }
        }
        void SizeInput(bool reach) {
            radius=new NumericUpDown {Minimum=reach?4:0,Maximum=reach?256:64,Value=reach?atlas.Reach:atlas.Radius};
            radius.ValueChanged+=(s,e)=>{
                if(reach)atlas.Reach=(int)radius.Value;
                else {atlas.Radius=(int)radius.Value;atlas.Preview();}
                atlas.Invalidate();
            };
            Add(form,LabelOf(reach?L.T("Zasięg (px)","Reach (px)"):L.T("Promień (px)","Radius (px)"),155),16,row,155,27);
            Add(form,radius,187,row,141,27);row+=37;
        }
        void PreviewState() {
            if(previewLabel!=null&&!previewLabel.IsDisposed) {
                previewLabel.Text=atlas.PreviewInfo!=""?atlas.PreviewInfo:atlas.Tool==8?L.T("Przeciągnij granicę, aby zobaczyć zmianę.","Drag a border to preview the change."):L.T("Kliknij pierwszy punkt na mapie.","Click the first point on the map.");
                previewOK.Enabled=atlas.CanCommit;previewCancel.Enabled=atlas.HasDraft;
                previewOK.BackColor=atlas.CanCommit?Sea:Color.FromArgb(224,233,234);
                previewCancel.BackColor=atlas.HasDraft?Slate:Color.FromArgb(224,233,234);
                if(atlas.Tool==8&&radius!=null)radius.Enabled=!atlas.HasDraft;
            }
            Info();
        }
        void Positions(Node n) {
            Section(L.T("OBIEKT NA MAPIE","MAP OBJECT"));
            ToolButton(2,"Miasto",16,98);ToolButton(3,"Armia",120,103);ToolButton(4,"Port",229,99);row+=39;
            ToolButton(5,"Manufaktura",16,152);ToolButton(6,"Środek",174,154);row+=50;
            var key=new[]{"city","army","port","manufactory","center"}[atlas.Tool-2];
            Note(L.T("Kliknij na mapie, aby ustawić wybrany obiekt. Możesz też wpisać współrzędne poniżej.","Click the map to place the selected object or enter coordinates below."));
            Section(L.T("WSPÓŁRZĘDNE","COORDINATES"));
            foreach(string axis in new[]{"x","y"}) {
                string path="gfx."+key+"."+axis;
                Field(path,axis.ToUpperInvariant(),n.PathValue(path));
            }
        }
        void Populate() {
            form.SuspendLayout();form.AutoScrollPosition=Point.Empty;
            while(form.Controls.Count>0)form.Controls[0].Dispose();
            previewLabel=null;radius=null;Tabs();
            row=4; fields.Clear();initial.Clear();
            var n=p.Provinces[id]; var state=p.At(id);
            heading.Text=p.Name(id);
            if(heading.Text=="")heading.Text=L.T("Prowincja ","Province ")+id;
            subtitle.Text="ID "+id+"    •    "+TerrainName(n.Read("terrain"))+
                (p.MapOnly?"":"    •    "+(state.Owner==""?L.T("bez właściciela","unowned"):state.Owner));
            if(mapMode&&page==AppearancePage)AppearanceMenu(n);
            else if(mapMode&&page==TerrainPage)TerrainPicker(n);
            else if(mapMode&&page==1)BrushControls();
            else if(mapMode&&page==2)Positions(n);
            else if(mapMode) {
                Section("DEFINICJA PROWINCJI");
                string[] keys={"name","city_name","terrain","type","sea_adjacency","climate","continent","region","area","culture","religion","goods","income","manpower","value","cot_modifier","colonization_difficulty"};
                string[] labels={"Nazwa / klucz","Nazwa miasta","Teren","Typ","ID morza","Klimat","Kontynent","Region","Obszar","Kultura","Religia","Towar","Dochód","Rekruci","Wartość kopalni","Modyfikator CoT","Kolonizacja"};
                for(int i=0;i<keys.Length;i++) {
                    string k=keys[i];
                    Field(k,labels[i],n.Read(k),i>=2&&i<=11&&i!=4?p.Provinces.Values.Select(v=>v.Read(k)):null);
                }
            } else {
                var data=p.ScenarioFields(id);
                if(page==0) {
                Section("PAŃSTWA");
                Field("owner","Właściciel",data["owner"],p.Countries.Keys);
                Field("control","Kontrola",data["control"],p.Countries.Keys);
                Field("national","Narodowa",data["national"]); Field("claims","Roszczenia",data["claims"]);
                Section("NADPISANIA SCENARIUSZA");
                string[] names={"Kultura","Religia","Towar","Dochód","Rekruci"};
                for(int i=0;i<Project.ProvinceKeys.Length;i++) {
                    string k=Project.ProvinceKeys[i];
                    Field(k,names[i],data[k],i<3?p.Provinces.Values.Select(v=>v.Read(k)):null);
                }
                } else if(page==1) {
                Section(state.City!=null&&state.City.Key=="tradingpost"?"FAKTORIA":"MIASTO");
                string[] labels={"Nazwa","Ludność","Poziom fortu","Stolica","Poborca","Sąd","Prawa miejskie","Stocznia","Koszary","Manufaktura"};
                for(int i=0;i<Project.CityKeys.Length;i++) {
                    string k=Project.CityKeys[i];
                    string[] options=null;
                    if(i==2)options=new[]{"0","1","2","3","4","5","6"};
                    if(i>2)options=k=="manufactory"?new[]{"","luxury","weapons","refinery","goods","navalequipment"}:new[]{"","yes","no"};
                    Field(k,labels[i],data[k],options);
                }
                } else {
                Section("ŹRÓDŁA I JEDNOSTKI");
                if(state.Owner!="")Note(L.T("Własność  •  ","Ownership  •  ")+p.Countries[state.Owner].Doc.Name);
                if(state.Control!="")Note(L.T("Kontrola  •  ","Control  •  ")+p.Countries[state.Control].Doc.Name);
                if(state.City!=null)Note(L.T("Miasto  •  ","City  •  ")+state.City.Doc.Name);
                foreach(var group in Project.ProvinceKeys.GroupBy(k=>(state.Source(k)??n).Doc.Name))Note(string.Join(", ",group)+"  •  "+group.Key);
                if(state.Units.Count>0)Note(L.T("Jednostki  •  ","Units  •  ")+string.Join(", ",state.Units));
                }
            }
            if((mapMode&&page==0)||(!mapMode&&page==2)) {
            var src=ActionButton(L.T("Edytuj plik źródłowy","Edit source file"),310,()=>Sources(mapMode?Project.Database:state.City!=null?state.City.Doc.Name:p.Scenario));
            Add(form,src,16,row+10,312,34);row+=62;
            }
            ContextControls();
            place.Text=atlas.Tool==8?L.T("Przeciągnij krawędź    •    Enter  zastosuj    •    Esc  anuluj","Drag an edge    •    Enter  apply    •    Esc  cancel"):
                atlas.IsShape?L.T("Kliknij, aby dodać punkt    •    Enter  zastosuj    •    Esc  anuluj","Click to add points    •    Enter  apply    •    Esc  cancel"):
                atlas.Drawing?L.T("Przeciągnij, aby malować    •    [  ]  promień","Drag to paint    •    [  ]  radius"):
                atlas.Tool!=0?L.T("Kliknij, aby ustawić obiekt","Click to place the object"):
                L.T("Kliknij prowincję, aby ją wybrać. Kliknij dwukrotnie, aby zmienić wygląd.","Click to select a province. Double-click to edit its appearance.");
            form.AutoScrollMinSize=new Size(0,row);
            form.ResumeLayout();
        }
        void Apply() {
            if(p==null||!Pending)return;
            var values=fields.ToDictionary(f=>f.Key,f=>f.Value.Text.Trim());
            if(mapMode)p.MapFields(id,values);
            else {
                if(values.ContainsKey("owner")&&values["owner"]!=initial["owner"]&&p.At(id).Units.Count>0&&!Confirm(L.T("Jednostki zachowają dotychczasową przynależność. Przenieść prowincję?","Units will remain with their current countries. Transfer the province?")))throw new OperationCanceledException();
                var combined=p.ScenarioFields(id);
                foreach(var field in values)combined[field.Key]=field.Value;
                p.UpdateScenario(id,combined);
            }
            RefreshData();
        }
        static Form Dialog(string title,int width,int height) {
            return new Form{Text="Kettler   /   "+title,Font=new Font("Segoe UI",10),StartPosition=FormStartPosition.CenterParent,BackColor=Paper,ClientSize=new Size(width,height),MinimizeBox=false,MinimumSize=new Size(450,200)};
        }
        void Create() {
            if(p==null)return;
            Apply();CheckDraft();
            using(var d=Dialog(L.T("Nowa prowincja","New province"),480,204)) {
                Add(d,LabelOf("ID "+(p.Provinces.Keys.Max()+1)+L.T("    /    wzorzec ","    /    template ")+p.Name(id),440),22,12,435,35);
                var name=new TextBox();Add(d,name,22,57,430,29);
                Add(d,LabelOf(L.T("Wpisz nazwę lub klucz lokalizacji i namaluj obszar pędzlem.","Enter a name or localisation key, then paint the area."),450),22,90,445,34);
                var ok=ActionButton(L.T("Utwórz i maluj","Create and paint"),175,()=>{
                    int next=p.Create(id,name.Text,p.Center(id));
                    id=next;ChangeView(1,1);RefreshData();layer.SelectedIndex=5;
                    d.DialogResult=DialogResult.OK;
                });
                Add(d,ok,276,145,175,38);d.AcceptButton=ok;
                d.ShowDialog(this);
            }
        }
        void Country() {
            if(p==null||p.Countries.Count==0)return;
            Apply();
            using(var d=Dialog(L.T("Państwa","Countries"),540,490)) {
                var tags=ListBoxOf(p.Countries.Keys.ToArray());
                Add(d,tags,24,18,176,32);
                if(p.At(id).Owner!="")tags.SelectedItem=p.At(id).Owner;
                var inputs=new Dictionary<string,TextBox>();
                string[] keys={"treasury","inflation","merchants","colonists","religion.type","ai","major","colonialnation"};
                string[] labels={"Skarbiec","Inflacja","Kupcy","Koloniści","Religia","Plik AI","Mocarstwo","Państwo kolonialne"};
                for(int i=0;i<keys.Length;i++) {
                    Add(d,LabelOf(L.Word(labels[i]),156),24,76+i*40,158,29);
                    inputs[keys[i]]=new TextBox();Add(d,inputs[keys[i]],188,76+i*40,320,29);
                }
                Action populate=()=>{foreach(var f in inputs)f.Value.Text=p.Countries[tags.Text].PathValue(f.Key);};
                populate();tags.SelectedIndexChanged+=(s,e)=>populate();
                Add(d,ActionButton(L.T("Plik kraju i jednostki","Country file and units"),215,()=>{Sources(p.Countries[tags.Text].Doc.Name);d.Close();}),285,15,222,34);
                Add(d,ActionButton(L.T("Zastosuj","Apply"),157,()=>{
                    Node country=p.Countries[tags.Text];var edits=new Edits();
                    foreach(var f in inputs) {
                        string value=f.Value.Text.Trim();
                        if(value==country.PathValue(f.Key))continue;
                        if(value!="" && keys.Take(4).Contains(f.Key))decimal.Parse(value,System.Globalization.CultureInfo.InvariantCulture);
                        edits.Set(country,f.Key,Project.Safe(value,f.Key=="ai"));
                    }
                    p.Commit("Państwo • "+tags.Text,edits); RefreshData();d.Close();
                }),350,421,157,39);
                d.ShowDialog(this);
            }
        }
        void Review() {if(p==null)return;RequireFinished();Apply();TextWindow(null,p.Report());}
        void Sources(string start) {if(p==null)return;Apply();TextWindow(start??p.Scenario??Project.Database,null);}
        void TextWindow(string start,string report) {
            using(var d=Dialog(start==null?L.T("Zmiany i ostrzeżenia","Changes and warnings"):L.T("Dokumenty projektu","Project files"),1000,700)) {
                var area=new TextBox{Multiline=true,AcceptsTab=true,AcceptsReturn=true,MaxLength=0,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Font=new Font("Consolas",10),ReadOnly=start==null,BackColor=Color.White};
                var bar=new FlowLayoutPanel{Height=51,Dock=DockStyle.Top,BackColor=Navy,Padding=new Padding(8,6,0,0)};
                var find=new TextBox{Width=154};
                if(start!=null) {
                    var docs=ListBoxOf(p.Docs.Keys.OrderBy(n=>n).ToArray());docs.Width=413;docs.DropDownWidth=680;
                    docs.SelectedItem=start;bar.Controls.Add(docs);
                    string active=start;
                    Action load=()=>{
                        area.Text=p.Docs[active].Text;area.Modified=false;
                        if(active==Project.Database) {
                            area.SelectionStart=p.Provinces[id].Start;area.ScrollToCaret();
                        }
                    };
                    docs.SelectedIndexChanged+=(s,e)=>{
                        if(docs.Text==active)return;
                        if(area.Modified&&!Confirm(L.T("Porzucić niezastosowane zmiany tekstu?","Discard unapplied text changes?"))){docs.SelectedItem=active;return;}
                        active=docs.Text;load();
                    };
                    d.Shown+=(s,e)=>load();
                    d.FormClosing+=(s,e)=>{if(area.Modified&&!Confirm(L.T("Porzucić zmiany tekstu?","Discard text changes?")))e.Cancel=true;};
                    bar.Controls.Add(ActionButton(L.T("Zastosuj plik","Apply file"),132,()=>{
                        string text=area.Text;
                        var doc=p.Docs[active];
                        if(doc.NL=="\n")text=text.Replace("\r\n","\n");
                        p.ReplaceText(doc,text);area.Modified=false; RefreshData(); d.Close();
                    }));
                } else area.Text=report;
                bar.Controls.Add(find);
                bar.Controls.Add(ActionButton(L.T("Szukaj dalej","Find next"),120,()=>{
                    if(find.Text.Length==0)return;
                    int i=area.Text.IndexOf(find.Text,area.SelectionStart+area.SelectionLength,StringComparison.OrdinalIgnoreCase);
                    if(i<0)i=area.Text.IndexOf(find.Text,StringComparison.OrdinalIgnoreCase);
                    if(i>=0){area.Select(i,find.Text.Length);area.Focus();area.ScrollToCaret();}
                }));
                d.Controls.Add(area);d.Controls.Add(bar);d.ShowDialog(this);
            }
        }
#if TEST
        public void CheckView(Project data,string root) {
            Attach(data); ShowInTaskbar=false;Opacity=0; Show(); Application.DoEvents();
            SelectID(461,true);ChangeView(1,0);
            string original=fields["population"].Text;
            fields["population"].Text="111111";Apply();
            if(p.ScenarioFields(461)["population"]!="111111")throw new InvalidDataException("Population form");
            Travel(false);
            if(fields["population"].Text!=original)throw new InvalidDataException("Undo form");
            Console.WriteLine("OK inspector edit and undo");
            Directory.CreateDirectory(root);
            foreach(bool mode in new[]{false,true}) {
                Switch(mode);ChangeView(0,0);SelectID(461,true);
                if(mode) {
                    ChangeView(2,2);var center=p.Center(461);
                    var target=new Point(center.X+1,center.Y+1);
                    atlas.Place(target);
                    if(p.Provinces[461].PathValue("gfx.city.x")!=target.X.ToString())throw new InvalidDataException("Map placement");
                    Travel(false);ChangeView(0,0);
                    Console.WriteLine("OK city position and undo");
                }
                using(var bitmap=new Bitmap(Width,Height)) {
                    DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));
                    bitmap.Save(Path.Combine(root,mode?"map.png":"scenario.png"));
                }
            }
            ChangeView(1,7);
            using(var bitmap=new Bitmap(Width,Height)) {
                DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));
                bitmap.Save(Path.Combine(root,"shade.png"));
            }
            TestAppearance(root);
            Switch(true);ChangeView(0,0);
            CheckDrawing(root);
            Hide();
        }
#endif
    }
}

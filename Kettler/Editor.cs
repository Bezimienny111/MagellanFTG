using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace Kettler {
    sealed partial class Editor : Form {
        static readonly Color Navy=Color.FromArgb(25,45,56), Slate=Color.FromArgb(47,68,79),
            Sea=Color.FromArgb(9,113,106), Paper=Color.FromArgb(247,249,249), Gold=Color.FromArgb(159,222,210);
        static readonly Font Bold=new Font("Segoe UI",9,FontStyle.Bold);
        readonly Atlas atlas=new Atlas{Dock=DockStyle.Fill};
        readonly Panel side=new Panel{Dock=DockStyle.Right,Width=366,BackColor=Paper};
        readonly Panel form=new Panel{Dock=DockStyle.Fill,AutoScroll=true,BackColor=Paper};
        readonly Panel tabs=new Panel{Dock=DockStyle.Top,Height=48,BackColor=Color.White};
        readonly ComboBox layer=ListBoxOf();
        readonly ComboBox search=new ComboBox{Width=165,AutoCompleteMode=AutoCompleteMode.SuggestAppend,AutoCompleteSource=AutoCompleteSource.ListItems};
        readonly Label place=LabelOf("",480), status=LabelOf("",340), heading=LabelOf("",344), subtitle=LabelOf("",344);
        readonly Button scenario=ButtonOf("Scenariusz",116), map=ButtonOf("Mapa",90), save=ButtonOf("Zapisz kopię",122);
        readonly Dictionary<string,Control> fields=new Dictionary<string,Control>();
        readonly Dictionary<string,string> initial=new Dictionary<string,string>();
        readonly List<Action> translate=new List<Action>();
        Button apply,undo,redo,language,newProvince,countries,structure,previewOK,previewCancel;
        CheckBox labels,overview,borderToggle;
        Label previewLabel;
        NumericUpDown radius;
        Project p;
        int id,row,page;
        bool mapMode,busy,loaded,saved;
        public Editor(string[] args) {
            Font=new Font("Segoe UI",9.5f);
            Text="Kettler   /   For the Glory"; BackColor=Navy;
            StartPosition=FormStartPosition.CenterScreen;
            ClientSize=new Size(1430,865); MinimumSize=new Size(1040,650);
            AutoScaleMode=AutoScaleMode.None;
            var header=new Panel{Dock=DockStyle.Top,Height=55,BackColor=Navy};
            var brand=LabelOf("KETTLER",140);
            brand.Font=new Font("Segoe UI",15,FontStyle.Bold);brand.ForeColor=Gold;
            Add(header,brand,18,6,125,40);
            Add(header,scenario,148,10,110,35);Add(header,map,260,10,85,35);
            scenario.Click+=(s,e)=>Switch(false); map.Click+=(s,e)=>Switch(true);
            var actions=new FlowLayoutPanel{Dock=DockStyle.Right,Width=602,Padding=new Padding(0,7,0,0),WrapContents=false};
            actions.Controls.Add(ActionButton("Otwórz",86,Open));
            actions.Controls.Add(undo=ActionButton("Cofnij",73,()=>Travel(false)));
            actions.Controls.Add(redo=ActionButton("Ponów",73,()=>Travel(true)));
            actions.Controls.Add(ActionButton("Zmiany",82,Review));
            save.BackColor=Sea; save.Click+=(s,e)=>Export();actions.Controls.Add(save);
            actions.Controls.Add(language=ActionButton("",52,Language));
            actions.Controls.Add(ActionButton("?",38,Help));
            header.Controls.Add(actions);
            var bar=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,BackColor=Color.FromArgb(232,239,240),Padding=new Padding(10,4,0,0),WrapContents=false};
            search.Margin=layer.Margin=new Padding(4,6,4,0);layer.Width=125;
            bar.Controls.Add(search); bar.Controls.Add(ActionButton("Znajdź",65,Find));
            bar.Controls.Add(layer);bar.Controls.Add(ActionButton("−",32,()=>Zoom(.75)));bar.Controls.Add(ActionButton("+",32,()=>Zoom(1.35)));
            bar.Controls.Add(ActionButton("Całość",64,atlas.Fit));
            bar.Controls.Add(labels=Toggle("Nazwy",true,v=>{atlas.Labels=v;atlas.Invalidate();}));
            bar.Controls.Add(borderToggle=Toggle("Granice",true,v=>{atlas.Borders=v;atlas.Invalidate();}));
            bar.Controls.Add(overview=Toggle("Minimapa",true,v=>{atlas.ShowOverview=v;atlas.Invalidate();}));
            bar.Controls.Add(countries=ActionButton("Kraje",85,Country));
            bar.Controls.Add(structure=ActionButton("Struktura",86,Structure));
            bar.Controls.Add(newProvince=ActionButton("+ Prowincja",118,Create));
            foreach(Control c in bar.Controls) {
                if(c is Button){c.BackColor=bar.BackColor;c.Height=31;((Button)c).FlatAppearance.MouseOverBackColor=Color.FromArgb(207,225,225);}
                c.ForeColor=Navy;
            }
            layer.SelectedIndexChanged+=(s,e)=>{if(layer.SelectedIndex>=0){atlas.Layer=layer.SelectedIndex;atlas.RefreshColors();}};
            search.SelectionChangeCommitted+=(s,e)=>BeginInvoke(new Action(Find));
            search.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Find();}};
            var footer=new Panel{Dock=DockStyle.Bottom,Height=31,BackColor=Navy,Padding=new Padding(12,0,12,0)};
            place.Dock=DockStyle.Fill; status.Dock=DockStyle.Right;status.TextAlign=ContentAlignment.MiddleRight;
            place.ForeColor=Color.White;status.ForeColor=Gold;footer.Controls.Add(place);footer.Controls.Add(status);
            var top=new Panel{Dock=DockStyle.Top,Height=73,BackColor=Color.White};
            heading.Font=new Font("Segoe UI",14,FontStyle.Bold);heading.AutoEllipsis=subtitle.AutoEllipsis=true;
            Add(top,heading,16,8,335,33);Add(top,subtitle,17,40,332,26);
            subtitle.ForeColor=Color.FromArgb(82,104,115);
            apply=ActionButton("Zastosuj zmiany    Ctrl + Enter",332,Apply);
            apply.Dock=DockStyle.Bottom; apply.Height=42;apply.BackColor=Sea;
            side.Controls.Add(form);side.Controls.Add(tabs);side.Controls.Add(top);side.Controls.Add(apply);
            Controls.Add(atlas);Controls.Add(side);Controls.Add(bar);Controls.Add(header);Controls.Add(footer);
            atlas.Appearance=()=>Guard(OpenAppearance);
            atlas.Pick=v=>Guard(()=>{Apply();SelectID(v,false);});
            atlas.Changed=()=>{saved=false;Info();};
            atlas.PreviewChanged=PreviewState;
            atlas.Status=s=>place.Text=s;
            atlas.Place=point=>Guard(()=>{
                Apply();
                string key="gfx."+new[]{"city","army","port","manufactory","center"}[atlas.Tool-2];
                p.MapFields(id,new Dictionary<string,string>{{key+".x",point.X.ToString()},{key+".y",point.Y.ToString()}});
                RefreshData();
            });
            foreach(Control host in new Control[]{header,actions,bar,side})foreach(Control c in host.Controls)
                if(c is Button||c is CheckBox) {
                    var item=c; string key=item.Text;
                    if(key!="")translate.Add(()=>item.Text=L.Word(key));
                }
            Relabel();SetMode(false);Info();
            Shown+=(s,e)=>{
                if(loaded)return;
                WindowState=FormWindowState.Maximized;
                if(args.Length>0)Guard(()=>LoadPath(args[0]));else Open();
            };
            FormClosing+=(s,e)=>{if(busy||!CanLeave())e.Cancel=true;};
        }
        void Relabel() {
            foreach(var entry in translate)entry();
            borderToggle.Text=L.T("Pokaż granice","Show borders");
            language.Text=L.T("EN","PL");
            int value=layer.SelectedIndex;
            layer.Items.Clear();
            foreach(string k in new[]{"Właściciele","Kontrola","Kultury","Religie","Teren","Numery ID","Towary","Cieniowanie"})layer.Items.Add(L.Word(k));
            layer.SelectedIndex=Math.Max(0,value);
            place.Text=L.T("Kliknij dwukrotnie prowincję, aby zmienić jej wygląd.    •    PPM  przesuń    •    Kółko  skala","Double-click a province to edit its appearance.    •    Right drag to pan    •    Wheel to zoom");
        }
        void Language() {
            var pending=fields.ToDictionary(pair=>pair.Key,pair=>pair.Value.Text);
            L.English=!L.English;
            Relabel();
            if(p!=null) {
                Populate();
                foreach(var pair in pending)if(fields.ContainsKey(pair.Key))fields[pair.Key].Text=pair.Value;
                Title();
            }
            Info();atlas.Invalidate();
#if !TEST
            L.Save();
#endif
        }
        void Title() {
            Text="Kettler   /   "+Path.GetFileName(p.Folder)+"   /   "+(p.MapOnly?L.Word("Mapa"):Path.GetFileNameWithoutExtension(p.Scenario));
        }
        static ComboBox ListBoxOf(params string[] values) {
            var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat};
            c.Items.AddRange(values);if(values.Length>0)c.SelectedIndex=0;return c;
        }
        static CheckBox Toggle(string title,bool value,Action<bool> changed) {
            var b=new CheckBox{Text=title,Checked=value,ForeColor=Color.White,AutoSize=true,Margin=new Padding(8,7,5,0)};
            b.CheckedChanged+=(s,e)=>changed(b.Checked);return b;
        }
        static Button ButtonOf(string title,int width) {
            var b=new Button{Text=title,Width=width,Height=35,Font=Bold,BackColor=Slate,ForeColor=Color.White,Cursor=Cursors.Hand,FlatStyle=FlatStyle.Flat};
            b.FlatAppearance.BorderSize=0; b.FlatAppearance.MouseOverBackColor=Color.FromArgb(23,136,131); return b;
        }
        static Button ActionButton(string title,int width,Action run) {
            var b=ButtonOf(title,width); b.Click+=(s,e)=>Guard(run);return b;
        }
        static Label LabelOf(string title,int width) {return new Label{Text=title,Width=width,Height=28,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Navy};}
        static void Add(Control parent,Control c,int x,int y,int w,int h) {c.SetBounds(x,y,w,h);parent.Controls.Add(c);}
        static void Guard(Action action) {
            try {action();}catch(OperationCanceledException){}catch(Exception ex){MessageBox.Show(ex.Message,"Kettler",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
        static bool Confirm(string msg) {return MessageBox.Show(msg,"Kettler",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;}
        bool Pending {get{return fields.Any(f=>f.Value.Text.Trim()!=initial[f.Key]);}}
        bool CanLeave() {return p==null||(!Pending && saved && !atlas.HasDraft)||Confirm(L.T("Zamknąć projekt bez zapisania bieżących zmian?","Close this project and discard unsaved changes?"));}
        void Work(Action job,Action done) {
            busy=true;Enabled=false;UseWaitCursor=true;
            Task.Factory.StartNew(job).ContinueWith(t=>BeginInvoke(new Action(()=>{
                Enabled=true;UseWaitCursor=false;busy=false;
                if(t.IsFaulted) {Info();MessageBox.Show(t.Exception.GetBaseException().Message,"Kettler",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                else Guard(done);
            })));
        }
        void Open() {
            if(!CanLeave())return;
            using(var d=new OpenFileDialog{Title=L.T("Kettler • wybierz scenariusz lub Map\\id.tbl","Kettler • select a scenario or Map\\id.tbl"),Filter=L.T("Scenariusz albo mapa FTG|*.eeg;*.eug;id.tbl|Mapa FTG|id.tbl","FTG scenario or map|*.eeg;*.eug;id.tbl|FTG map|id.tbl"),InitialDirectory=p==null?"":Path.Combine(p.Folder,"Scenarios")})
                if(d.ShowDialog()==DialogResult.OK)LoadPath(d.FileName);
        }
        void LoadPath(string path) {
            path=Path.GetFullPath(path);
            var parent=Directory.GetParent(path);
            bool onlyMap=Path.GetFileName(path).Equals("id.tbl",StringComparison.OrdinalIgnoreCase);
            while(parent!=null&&!parent.Name.Equals(onlyMap?"Map":"Scenarios",StringComparison.OrdinalIgnoreCase))parent=parent.Parent;
            if(parent==null)throw new IOException(L.T("Wybierz plik z folderu Scenarios lub Map.","Select a file from the Scenarios or Map folder."));
            string folder=parent.Parent.FullName;
            if(File.Exists(Path.Combine(folder,"FTG.exe")))throw new IOException(L.T("Wybierz plik z folderu moda FTG.","Choose a file inside an FTG mod folder."));
            Project next=null;status.Text=L.T("Wczytywanie mapy i scenariusza…","Loading map and scenario…");
            Work(()=>next=new Project(folder,onlyMap?null:path.Substring(folder.Length+1)),()=>Attach(next));
        }
        void Attach(Project next) {
            lastZoom=0;loaded=true; saved=true;p=atlas.Data=next;
            Title();
            scenario.Enabled=!p.MapOnly;
            SetMode(p.MapOnly); RebuildSearch();
            int first=p.States.Where(v=>v.Value.Owner=="BYZ"&&v.Value.City!=null&&v.Value.City.Read("capital")=="yes").Select(v=>v.Key).FirstOrDefault();
            if(first==0)first=p.Countries.Values.SelectMany(n=>n.All("city")).Select(n=>n.Number("location")).FirstOrDefault(i=>i>0&&p.Provinces.ContainsKey(i));
            atlas.Zoom=1.35;
            SelectID(first>0?first:p.Provinces.Keys.First(i=>i>0),true);
            if(p.MapOnly)atlas.Fit();
            atlas.RefreshColors();
            Relabel();
        }
        void Info() {
            undo.Enabled=atlas.HasDraft||p!=null&&p.Undo.Count>0;
            redo.Enabled=!atlas.HasDraft&&p!=null&&p.Redo.Count>0;
            status.Text=p==null?L.T("Wybierz scenariusz lub mapę","Open a scenario or map"):
                (p.Warnings.Count>0?L.T("Ostrzeżenia  ","Warnings  ")+p.Warnings.Count+"     /     ":"")+L.T("Zmiany  ","Changes  ")+p.Undo.Count+(saved?"   ✓":"");
        }
        void RebuildSearch() {
            search.BeginUpdate(); search.Items.Clear();
            search.Items.AddRange(p.Provinces.Keys.Where(i=>i>0).OrderBy(i=>i).Select(i=>i+"  "+p.Name(i)).ToArray());
            search.EndUpdate();
        }
        void Find() {
            if(p==null)return;
            Guard(()=>{
                string text=search.Text.Trim();
                int value;
                if(!int.TryParse(text.Split(' ')[0],out value)) {
                    value=p.Provinces.Keys.FirstOrDefault(k=>k!=0&&p.Name(k).IndexOf(text,StringComparison.CurrentCultureIgnoreCase)>=0);
                    if(p.Countries.ContainsKey(text.ToUpperInvariant()))value=p.Countries[text.ToUpperInvariant()].All("city").OrderByDescending(c=>c.Read("capital")=="yes").Select(c=>c.Number("location")).FirstOrDefault();
                }
                if(value<=0||!p.Provinces.ContainsKey(value))throw new InvalidDataException(L.T("Nie znaleziono prowincji.","Province not found."));
                Apply(); CheckDraft();atlas.Zoom=Math.Max(1,atlas.Zoom);SelectID(value,true);
            });
        }
        void SelectID(int value,bool go) {
            id=atlas.Selected=value;
            search.Text=id+"  "+p.Name(id);
            if(go)atlas.Go(p.Center(id));
            Populate();atlas.Invalidate(); Info();
        }
        void Zoom(double factor){atlas.ScaleBy(factor,new Point(atlas.Width/2,atlas.Height/2));}
        void RefreshData() {
            saved=false; if(!p.Provinces.ContainsKey(id))id=p.Provinces.Keys.First(k=>k>0);
            if(search.Items.Count!=p.Provinces.Count-1||mapMode)RebuildSearch();
            SelectID(id,false);atlas.RefreshColors();
        }
        void Travel(bool forward) {
            if(p==null)return;
            atlas.EndStroke();
            if(atlas.HasDraft){if(!forward)atlas.RemovePoint();return;}
            if((forward?p.Redo:p.Undo).Count==0)return;
            if(Pending&&!Confirm(L.T("Odrzucić niezastosowane pola formularza?","Discard unapplied field changes?")))return;
            p.Travel(forward);RefreshData();
        }
        void ChangeView(int nextPage,int nextTool) {
            if(p==null)return;
            Apply();CheckDraft();
            if(nextPage==AppearancePage)RestoreView();
            page=nextPage;
            int old=atlas.Tool;
            atlas.Tool=nextTool;
            atlas.Cursor=nextTool==0?Cursors.Default:Cursors.Cross;
            if(nextTool==Atlas.BorderTool)borderToggle.Checked=true;
            if(nextTool==7){layer.SelectedIndex=7;atlas.Zoom=Math.Max(1,atlas.Zoom);}
            else if(atlas.Drawing && (old==7||old==0||!atlas.Borders||layer.SelectedIndex==7))layer.SelectedIndex=5;
            else if(!atlas.Drawing && (old!=0||nextPage==TerrainPage||nextPage==AppearancePage))layer.SelectedIndex=4;
            if(atlas.Drawing&&atlas.Zoom<.5){atlas.Zoom=1.5;atlas.Go(p.Center(id));}
            Populate();atlas.Invalidate();
        }
        void CheckDraft() {
            if(!atlas.HasDraft)return;
            if(!Confirm(L.T("Porzucić podgląd rysunku?","Discard the drawing preview?")))throw new OperationCanceledException();
            atlas.CancelDraft();
        }
        void RequireFinished() {
            if(atlas.HasDraft)throw new InvalidOperationException(L.T("Zastosuj rysunek klawiszem Enter lub anuluj klawiszem Esc.","Press Enter to apply the drawing or Esc to cancel it."));
        }
        void SetMode(bool mode) {
            if(!mode)RestoreView();
            mapMode=mode;page=mode?AppearancePage:0;atlas.CancelDraft();atlas.Tool=0;atlas.Cursor=Cursors.Default;
            scenario.BackColor=mode?Navy:Sea; map.BackColor=mode?Sea:Navy;
            layer.SelectedIndex=mode?4:0;
            ContextControls();
        }
        void ContextControls() {
            side.Visible=p!=null;
            apply.Visible=p!=null&&!atlas.Drawing&&fields.Count>0;
            save.Enabled=p!=null;map.Enabled=p!=null;scenario.Enabled=p!=null&&!p.MapOnly;
            labels.Visible=overview.Visible=!atlas.Drawing;
            layer.Enabled=atlas.Tool!=7&&!(mapMode&&page==TerrainPage);
            atlas.TerrainPreview=mapMode&&page!=1;
            borderToggle.Visible=atlas.Tool!=Atlas.BorderTool;
            newProvince.Visible=mapMode&&page==AppearancePage;
            countries.Visible=structure.Visible=p!=null&&!mapMode;
            Info();
        }
        void Switch(bool mode) {Guard(()=>{if(p==null||mapMode==mode)return;Apply();CheckDraft();SetMode(mode);Populate();});}
        void Export() {
            if(p==null)return;
            Guard(()=>{
                atlas.EndStroke(); RequireFinished();Apply();
                using(var d=new SaveFileDialog {Title=L.T("Nowy katalog moda i plik mod_*.txt","New mod folder and mod_*.txt file"),FileName=Path.GetFileName(p.Folder)+"_Kettler",InitialDirectory=Path.GetDirectoryName(p.Folder),AddExtension=false,Filter=L.T("Nowy folder moda|*.*","New mod folder|*.*")}) {
                    if(d.ShowDialog()!=DialogResult.OK)return;
                    string path=d.FileName;
                    if(!Confirm(L.T("Utworzyć nowy mod?\r\n","Create a new mod?\r\n")+path+L.T("\r\n\r\nZmiany: ","\r\n\r\nChanges: ")+p.Undo.Count+L.T("    Ostrzeżenia: ","    Warnings: ")+p.Warnings.Count+L.T("\r\nOryginał pozostanie bez zmian.","\r\nThe original will remain unchanged.")))return;
                    Work(()=>p.Export(path,msg=>BeginInvoke(new Action(()=>status.Text=msg))),()=>{
                        saved=true;Info();MessageBox.Show(L.T("Zapisano kopię w ","Copy saved to ")+path+L.T("\r\nOtwarty projekt nadal wskazuje oryginał.","\r\nThe open project still points to the original."),"Kettler");
                    });
                }
            });
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys key) {
            if(busy)return true;
            if(key==Keys.Escape&&atlas.HasDraft)atlas.CancelDraft();
            else if(key==Keys.Escape&&mapMode&&page!=AppearancePage)Guard(OpenAppearance);
            else if(key==Keys.Escape&&mapMode&&!p.MapOnly)Switch(false);
            else if(atlas.HasDraft&&!search.ContainsFocus&&(key==Keys.Enter||key==(Keys.Control|Keys.Enter)))atlas.CommitDraft();
            else if(atlas.HasDraft&&!search.ContainsFocus&&key==Keys.Back)atlas.RemovePoint();
            else if(key==(Keys.Control|Keys.S))Export();
            else if(key==(Keys.Control|Keys.O))Guard(Open);
            else if(key==(Keys.Control|Keys.Enter))Guard(Apply);
            else if(key==(Keys.Control|Keys.F)){search.Focus();search.SelectAll();}
            else if(key==(Keys.Control|Keys.Z)&&!Pending)Guard(()=>Travel(false));
            else if(key==(Keys.Control|Keys.Y)&&!Pending)Guard(()=>Travel(true));
            else if(mapMode&&atlas.Focused&&(key==Keys.B||key==Keys.G||key==Keys.L||key==Keys.P))
                Guard(()=>ChangeView(1,key==Keys.B?1:key==Keys.G?8:key==Keys.L?9:10));
            else if(atlas.Focused&&radius!=null&&radius.Enabled&&(key==Keys.OemOpenBrackets||key==Keys.OemCloseBrackets))
                radius.Value=Math.Max(radius.Minimum,Math.Min(radius.Maximum,radius.Value+(key==Keys.OemOpenBrackets?-1:1)));
            else return base.ProcessCmdKey(ref msg,key);
            return true;
        }
        void Help() {
            MessageBox.Show(L.T(
                "Wybierz scenariusz .eeg lub .eug albo samą mapę id.tbl. Prawy przycisk przesuwa widok, kółko zmienia skalę.\r\n\r\nKliknij dwukrotnie prowincję lub wybierz Edytuj wygląd prowincji. Wybierz kształt, rodzaj terenu, cieniowanie lub położenie obiektów. Esc cofa do menu.\r\n\r\nKształt i granice\r\nG   Przesuń wspólną granicę, przeciągając biały uchwyt.\r\nB   Maluj ID wybranej prowincji.\r\nL   Wyznacz łamaną.   P   Wypełnij wielokąt.\r\n\r\nCtrl + klik pobiera ID. Klawisze [ i ] zmieniają rozmiar. Przeciągaj punkty, aby je poprawić. Backspace usuwa ostatni punkt. Enter zatwierdza podgląd, Esc go anuluje. Skróty rysowania działają na mapie.\r\n\r\nScenariusz → Prowincja\r\nTagi oddzielaj spacjami. Własność i kontrola są niezależne. Wyczyszczenie nadpisania przywraca dane z mapy.\r\n\r\nCtrl + Enter stosuje pola. Ctrl + Z / Y cofa lub ponawia. Ctrl + S zapisuje nową kopię moda.",
                "Choose an .eeg or .eug scenario or open id.tbl for map editing only. Right drag to pan and scroll to zoom.\r\n\r\nDouble-click a province or choose Edit province appearance. Select shape, terrain, shading or object placement. Esc returns to the menu.\r\n\r\nShape and borders\r\nG   Drag a white handle to move a shared border.\r\nB   Paint the selected province ID.\r\nL   Draw a polyline.   P   Fill a polygon.\r\n\r\nCtrl + click picks a province. [ and ] change the size. Drag points to adjust them. Backspace removes the last point. Enter applies the preview and Esc cancels it. Drawing shortcuts work when the map has focus.\r\n\r\nScenario → Province\r\nSeparate tags with spaces. Ownership and control are independent. Clear an override to restore map data.\r\n\r\nCtrl + Enter applies fields. Ctrl + Z / Y undoes or redoes changes. Ctrl + S saves a new mod copy."),"Kettler   /   1.2.1");
        }
    }
}

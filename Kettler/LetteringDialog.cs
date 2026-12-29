using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Kettler {
    sealed partial class Editor {
        void EditLettering() {
            Apply();CheckDraft();
            if(p.Extent(id).IsEmpty)throw new InvalidOperationException(L.T("Najpierw namaluj obszar prowincji.","Paint the province first."));
            using(var dialog=new LetteringDialog(p,id))
                if(dialog.ShowDialog(this)==DialogResult.OK) {
                    RefreshData();layer.SelectedIndex=7;labels.Checked=false;
                    atlas.Zoom=Math.Max(2,atlas.Zoom);
                    atlas.Go(p.Lettering.ContainsKey(id)?Point.Round(p.Lettering[id].At(.5f)):p.Center(id));
                }
        }
        sealed class LetteringDialog : Form {
            sealed class View : Panel {
                public View(){DoubleBuffered=true;ResizeRedraw=true;TabStop=true;Cursor=Cursors.Cross;}
            }
            readonly View view=new View{Dock=DockStyle.Fill};
            readonly Panel options=new Panel{Dock=DockStyle.Right,Width=325,BackColor=Paper,AutoScroll=true};
            readonly Project data;
            readonly int province;
            readonly MapLabel label;
            readonly Dictionary<string,Point> icons;
            readonly TextBox input=new TextBox{MaxLength=64,Name="LetterText"};
            readonly ComboBox fonts=ListBoxOf();
            readonly ComboBox level=ListBoxOf();
            readonly NumericUpDown height=Number(5,32,.5m),gap=Number(0,12,.25m),ink=Number(1,63,1),radius=Number(1,18,1);
            readonly CheckBox marks=new CheckBox{Checked=true},restore=new CheckBox{Appearance=System.Windows.Forms.Appearance.Button,TextAlign=ContentAlignment.MiddleCenter};
            readonly Label message=LabelOf("",283);
            readonly Button applyLabel,remove;
            readonly HashSet<int> mask=new HashSet<int>();
            readonly Stack<List<int>> strokes=new Stack<List<int>>();
            Point cursorPoint=new Point(-10000,-10000);
            Dictionary<int,byte> repaired=new Dictionary<int,byte>(),tones=new Dictionary<int,byte>();
            int drag=-1,z,row=16;
            PointF anchor,centre,last;
            double zoom=3;
            bool updating,guide=true;
            string warning="";
            static NumericUpDown Number(int min,int max,decimal inc) {
                return new NumericUpDown{Minimum=min,Maximum=max,Increment=inc,DecimalPlaces=inc==1?0:2};
            }
            void Field(string title,Control c) {
                Add(options,LabelOf(title,184),16,row,188,28);Add(options,c,206,row,84,28);row+=34;
            }
            void Full(Control c,int size) {Add(options,c,16,row,274,size);row+=size+7;}
            void Pair(Button a,Button b) { Add(options,a,16,row,134,33);Add(options,b,156,row,134,33);row+=40; }
            void Title(string text) {
                var t=LabelOf(text,274);t.Font=Bold;t.ForeColor=Sea;Full(t,22);
            }
            public LetteringDialog(Project project,int id) {
                data=project;province=id;icons=data.Objects(id);
                Text="Kettler   /   "+L.T("Napis na mapie","Map lettering")+"   ·   "+id+"   "+project.Name(id);
                Font=new Font("Segoe UI",9.5f);StartPosition=FormStartPosition.CenterParent;
                MinimumSize=new Size(810,560);ClientSize=new Size(1130,815);
                BackColor=Navy;
                var sidePanel=new Panel{Dock=DockStyle.Right,Width=325,BackColor=Paper};
                var bottom=new Panel{Dock=DockStyle.Bottom,Height=60,BackColor=Color.White};
                var footer=new Label{Dock=DockStyle.Bottom,Height=52,Padding=new Padding(14,0,14,0),TextAlign=ContentAlignment.MiddleLeft,ForeColor=Color.White,
                    Text=L.T("Przeciągnij końce i złoty uchwyt łuku. Przeciągnij tło, aby przesunąć napis. Prawy przycisk przesuwa mapę, kółko zmienia skalę.",
                    "Drag the endpoints and gold curve handle. Drag the background to move text. Right-drag to pan and use the wheel to zoom.")};
                Controls.Add(view);Controls.Add(footer);Controls.Add(sidePanel);
                sidePanel.Controls.Add(options);sidePanel.Controls.Add(bottom);
                applyLabel=ActionButton(L.T("Zastosuj","Apply"),157,()=>Accept(false));applyLabel.Name="CommitLetter";applyLabel.BackColor=Sea;
                var cancel=ButtonOf(L.T("Anuluj","Cancel"),112);cancel.DialogResult=DialogResult.Cancel;
                Add(bottom,cancel,16,11,112,38);Add(bottom,applyLabel,136,11,171,38);CancelButton=cancel;AcceptButton=applyLabel;
                MapLabel original;
                bool existing=data.Lettering.TryGetValue(id,out original);
                label=existing?original.Copy():new MapLabel{Text=data.Name(id)};
                if(label.Text.Length>64)label.Text=label.Text.Substring(0,64);
                if(!existing)data.FitLabel(id,label);
                Title(L.T("NAPIS NA MAPIE","MAP LETTERING"));
                input.Text=label.Text;Full(input,28);
                var installed=new HashSet<string>(FontFamily.Families.Select(f=>f.Name));
                foreach(string face in new[]{"Times New Roman","Garamond","Palatino Linotype","Georgia","Cambria","Book Antiqua","Arial"})
                    if(installed.Contains(face))fonts.Items.Add(face);
                fonts.SelectedItem=label.Family;
                if(fonts.SelectedIndex<0)fonts.SelectedIndex=0;
                Full(fonts,28);
                Field(L.T("Wysokość liter (px)","Cap height (px)"),height);
                Field(L.T("Odstępy (px)","Letter spacing (px)"),gap);
                Field(L.T("Ton tuszu (63 = czerń)","Ink tone (63 = black)"),ink);
                ink.Value=label.Tone;SyncSize();
                Pair(ActionButton(L.T("Dopasuj","Auto fit"),134,Fit),ActionButton(L.T("Wyprostuj","Straighten"),134,()=>{label.Straighten();UpdatePreview();}));
                Title(L.T("PODGLĄD","PREVIEW"));
                foreach(int i in data.Levels)level.Items.Add("Lightmap "+(i+1)+"    /    1:"+ (1<<i));
                level.SelectedIndex=0;Full(level,28);
                marks.Text=L.T("Uchwyty, ikony i granica","Handles, icons and border");Full(marks,24);
                Pair(ActionButton(L.T("Cała prowincja","Fit province"),134,Frame),ActionButton(L.T("Skala 1:1","Actual size"),134,()=>{zoom=1.0/(1<<z);view.Invalidate();}));
                message.TextAlign=ContentAlignment.MiddleLeft;Full(message,55);
                Title(L.T("ODTWARZANIE TŁA","BACKGROUND REPAIR"));
                restore.Text=L.T("Pędzel do starego napisu","Brush for original lettering");Full(restore,34);
                radius.Value=4;Field(L.T("Promień pędzla (px)","Brush radius (px)"),radius);
                Full(LabelOf(L.T("Zamaluj stare litery. Puść przycisk, aby odtworzyć tło. Wyłącz pędzel, by ustawić nowy napis.",
                    "Cover the old letters. Release to repair the background. Turn off the brush to place new text."),274),64);
                Pair(ActionButton(L.T("Cofnij ruch","Undo stroke"),134,UndoBrush),
                    ActionButton(L.T("Wyczyść maskę","Clear mask"),134,()=>{strokes.Clear();mask.Clear();repaired.Clear();UpdatePreview();}));
                Full(ActionButton(L.T("Zastosuj tylko tło","Apply repair only"),274,()=>Accept(true)),32);
                remove=ActionButton(L.T("Usuń napis Kettlera","Delete Kettler label"),274,()=>{
                    if(!Confirm(L.T("Usunąć zapisany napis?","Delete the saved label?")))return;
                    data.SetLettering(province,null,new Dictionary<int,byte>());DialogResult=DialogResult.OK;
                });
                if(existing)Full(remove,32);else remove.Dispose();
                input.TextChanged+=(s,e)=>UpdatePreview();fonts.SelectedIndexChanged+=(s,e)=>UpdatePreview();
                foreach(var c in new[]{height,gap,ink})c.ValueChanged+=(s,e)=>UpdatePreview();
                level.SelectedIndexChanged+=(s,e)=>{z=data.Levels[level.SelectedIndex];UpdatePreview();};
                marks.CheckedChanged+=(s,e)=>{guide=marks.Checked;view.Invalidate();};
                restore.CheckedChanged+=(s,e)=>{restore.BackColor=restore.Checked?Gold:Paper;UpdatePreview();};
                view.Paint+=(s,e)=>Render(e.Graphics);
                view.MouseDown+=Start;view.MouseMove+=MovePointer;
                view.MouseLeave+=(s,e)=>{cursorPoint=new Point(-10000,-10000);view.Invalidate();};
                view.MouseUp+=(s,e)=>EndDrag();
                view.MouseCaptureChanged+=(s,e)=>{if(!view.Capture)EndDrag();};
                view.MouseWheel+=(s,e)=>{
                    var pt=World(e.Location);
                    zoom=Math.Min(20,Math.Max(.0625,zoom*(e.Delta>0?1.25:.8)));
                    var after=World(e.Location);centre.X+=pt.X-after.X;centre.Y+=pt.Y-after.Y;view.Invalidate();
                };
                Frame();UpdatePreview();
                Shown+=(s,e)=>{Frame();view.Focus();};
            }
            void SyncSize(){
                updating=true;height.Value=(decimal)label.Height;gap.Value=(decimal)label.Gap;updating=false;
            }
            void Fit() {
                label.Height=Math.Max(10,(float)height.Value);
                data.FitLabel(province,label,repaired);SyncSize();Frame();UpdatePreview();
            }
            void Frame() {
                var b=data.Extent(province);
                centre=new PointF(b.Left+b.Width*.5f,b.Top+b.Height*.5f);
                zoom=Math.Max(.0625,Math.Min(12,Math.Min(view.Width/(b.Width+35.0),view.Height/(b.Height+35.0))));
                view.Invalidate();
            }
            void Accept(bool repairOnly) {
                if(repairOnly&&repaired.Count==0)throw new InvalidOperationException(L.T("Najpierw użyj pędzla.","Use the brush first."));
                if(!repairOnly&&(!applyLabel.Enabled||(warning!=""&&!Confirm(warning+L.T(" Kontynuować?"," Continue?")))))return;
                MapLabel old;data.Lettering.TryGetValue(province,out old);
                data.SetLettering(province,repairOnly?old:label,repaired);
                DialogResult=DialogResult.OK;
            }
            void UpdatePreview() {
                if(updating)return;
                label.Text=input.Text;label.Family=fonts.Text;label.Height=(float)height.Value;
                label.Gap=(float)gap.Value;label.Tone=(int)ink.Value;
                bool outside=true;warning="";
                try {
                    label.Draw();
                    if(new[]{label.A,label.C,label.B}.Any(pt=>!Project.Inside((int)Math.Floor(pt.X),(int)Math.Floor(pt.Y))))
                        throw new InvalidDataException(L.T("Przesuń uchwyty na mapę.","Move the handles onto the map."));
                    warning=data.Collision(province,label,out outside);
                    if(warning==""&&label.Mask.Keys.Any(k=>!repaired.ContainsKey(k)&&data.Ground(k)>=47))
                        warning=L.T("Możliwe nałożenie na stary napis.","Possible overlap with old lettering.");
                } catch(InvalidDataException ex){warning=ex.Message;}
                applyLabel.Enabled=!outside&&!restore.Checked;
                var others=data.Lettering.Where(pair=>pair.Key!=province).Select(pair=>pair.Value);
                if(!restore.Checked)others=others.Concat(new[]{label});
                tones=data.Tones(z,others,repaired,null);
                message.ForeColor=restore.Checked||warning==""?Sea:Color.FromArgb(153,63,23);
                message.Text=restore.Checked?L.T("Wyłącz pędzel, aby zobaczyć nowy napis. Zmienione piksele: ","Turn the brush off to see new text. Repaired pixels: ")+repaired.Count:
                    warning==""?L.T("Napis mieści się w prowincji.","Label fits inside the province."):warning;
                view.Invalidate();
            }
            PointF World(PointF pt) {
                return new PointF(centre.X+(float)((pt.X-view.Width*.5)/zoom),centre.Y+(float)((pt.Y-view.Height*.5)/zoom));
            }
            PointF ScreenPoint(PointF pt) {
                return new PointF((float)((pt.X-centre.X)*zoom+view.Width*.5),(float)((pt.Y-centre.Y)*zoom+view.Height*.5));
            }
            void Start(object s,MouseEventArgs e) {
                view.Focus();anchor=e.Location;last=World(e.Location);
                if(e.Button!=MouseButtons.Left)drag=4;
                else if(restore.Checked){drag=5;strokes.Push(new List<int>());Stamp(last);view.Invalidate();}
                else if(guide&&MapLabel.Distance(ScreenPoint(label.A),e.Location)<12)drag=0;
                else if(guide&&MapLabel.Distance(ScreenPoint(label.B),e.Location)<12)drag=2;
                else if(guide&&MapLabel.Distance(ScreenPoint(label.C),e.Location)<12)drag=1;
                else drag=3;
                view.Capture=true;
            }
            void Stamp(PointF pt) {
                int r=(int)radius.Value;
                int x=(int)Math.Floor(pt.X),y=(int)Math.Floor(pt.Y);
                for(int j=-r;j<=r;j++)for(int i=-r;i<=r;i++)
                    if(i*i+j*j<=r*r&&data.Inset(province,x+i,y+j,2)) {
                        int k=(y+j)*Project.W+x+i;
                        if(mask.Add(k))strokes.Peek().Add(k);
                    }
            }
            void UndoBrush() {
                if(strokes.Count==0||drag==5)return;
                mask.ExceptWith(strokes.Pop());repaired=data.RestoreGround(province,mask);UpdatePreview();
            }
            protected override bool ProcessCmdKey(ref Message msg, Keys key) {
                if(key==(Keys.Control|Keys.Z)&&restore.Checked&&!input.Focused){UndoBrush();return true;}
                return base.ProcessCmdKey(ref msg,key);
            }
            void MovePointer(object s,MouseEventArgs e) {
                cursorPoint=e.Location;
                if(restore.Checked)view.Invalidate();
                if(drag<0)return;
                float dx=(float)((e.X-anchor.X)/zoom),dy=(float)((e.Y-anchor.Y)/zoom);
                anchor=e.Location;
                if(drag==4) {
                    centre.X=Math.Max(0,Math.Min(Project.W,centre.X-dx));centre.Y=Math.Max(0,Math.Min(Project.H,centre.Y-dy));
                    view.Invalidate();return;
                }
                if(drag==5) {
                    var q=World(e.Location);
                    int n=(int)Math.Ceiling(MapLabel.Distance(last,q));
                    for(int i=1;i<=n;i++)Stamp(new PointF(last.X+(q.X-last.X)*i/n,last.Y+(q.Y-last.Y)*i/n));
                    last=q;view.Invalidate();return;
                }
                var a=label.A;var b=label.B;var c=label.C;
                if(drag==0||drag==3){a.X+=dx;a.Y+=dy;}
                if(drag==1||drag==3){c.X+=dx;c.Y+=dy;}
                if(drag==2||drag==3){b.X+=dx;b.Y+=dy;}
                if(new[]{a,b,c}.Any(pt=>!Project.Inside((int)Math.Floor(pt.X),(int)Math.Floor(pt.Y))))return;
                label.A=a;label.B=b;label.C=c;UpdatePreview();
            }
            void EndDrag() {
                int action=drag;drag=-1;view.Capture=false;
                if(action==5){
                    if(strokes.Peek().Count==0)strokes.Pop();
                    repaired=data.RestoreGround(province,mask);UpdatePreview();
                }
            }
            void Render(Graphics g) {
                int w=view.Width,h=view.Height;
                if(w<1||h<1)return;
                var origin=World(Point.Empty);
                int[] pixels=new int[w*h];
                int lastY=-1;
                for(int j=0;j<h;j++) {
                    int y=(int)Math.Floor(origin.Y+j/zoom);
                    if(y<0||y>=Project.H)continue;
                    if(y==lastY){Array.Copy(pixels,(j-1)*w,pixels,j*w,w);continue;}
                    lastY=y;
                    int lastX=-1;
                    for(int i=0;i<w;i++) {
                        int x=(int)Math.Floor(origin.X+i/zoom);
                        if(x<0||x>=Project.W)continue;
                        if(x==lastX){pixels[j*w+i]=pixels[j*w+i-1];continue;}
                        lastX=x;
                        int k=y*Project.W+x,u=(y>>z)*Project.W+(x>>z);
                        byte tone;
                        if(!tones.TryGetValue(u,out tone))tone=data.Background(z,u);
                        int gray=255-tone*4,rgb=gray*0x010101;
                        if(guide&&data.Pixels[k]==province&&!data.Inset(province,x,y,1))rgb=0x21877F;
                        if(drag==5&&mask.Contains(k))rgb=0xE2A74E;
                        pixels[j*w+i]=rgb;
                    }
                }
                using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppRgb)) {
                    var bits=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bitmap.PixelFormat);
                    Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);bitmap.UnlockBits(bits);
                    g.DrawImageUnscaled(bitmap,0,0);
                }
                if(restore.Checked) {
                    float r=(float)(zoom*(double)radius.Value);
                    g.DrawEllipse(Pens.DarkSlateGray,cursorPoint.X-r,cursorPoint.Y-r,2*r,2*r);
                }
                if(!guide)return;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var pen=new Pen(Color.FromArgb(180,7,92,93),1.5f)) {
                    pen.DashStyle=DashStyle.Dash;
                    foreach(var icon in icons) {
                        var pt=ScreenPoint(icon.Value);
                        g.DrawRectangle(pen,pt.X-(float)zoom*10,pt.Y-(float)zoom*9,(float)zoom*20,(float)zoom*18);
                        if(zoom>=1.5)g.DrawString(Project.IconName(icon.Key),Font,Brushes.DarkSlateGray,pt.X-(float)zoom*10,pt.Y-(float)zoom*9-19);
                    }
                    if(restore.Checked)return;
                    g.DrawLines(pen,Enumerable.Range(0,61).Select(i=>ScreenPoint(label.At(i/60f))).ToArray());
                    pen.DashStyle=DashStyle.Solid;
                    foreach(var handle in new[]{label.A,label.B,label.C}) {
                        var pt=ScreenPoint(handle);
                        g.FillEllipse(handle==label.C?Brushes.Gold:Brushes.White,pt.X-6,pt.Y-6,12,12);
                        g.DrawEllipse(pen,pt.X-6,pt.Y-6,12,12);
                    }
                }
            }
#if TEST
            void CaptureLettering(string output,string stage) {
                var name=Path.GetFileNameWithoutExtension(output)+stage+".png";
                using(var bmp=new Bitmap(Width,Height)) {
                    DrawToBitmap(bmp,new Rectangle(Point.Empty,Size));
                    bmp.Save(Path.Combine(Path.GetDirectoryName(output),name),System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            public void CheckDialog(string output) {
                ShowInTaskbar=false;Opacity=0;Show();Application.DoEvents();
                restore.Checked=true;radius.Value=12;marks.Checked=false;
                CaptureLettering(output,"-original");
                var from=Point.Round(ScreenPoint(new Point(11392+448,2688+235)));
                var to=Point.Round(ScreenPoint(new Point(11392+417,2688+335)));
                Start(view,new MouseEventArgs(MouseButtons.Left,1,from.X,from.Y,0));
                MovePointer(view,new MouseEventArgs(MouseButtons.Left,1,to.X,to.Y,0));
                CaptureLettering(output,"-brush");
                EndDrag();
                cursorPoint=new Point(-10000,-10000);
                CaptureLettering(output,"-repair");
                if(repaired.Count<2000||repaired.Values.Any(v=>v>=42))throw new Exception("SURIYE repair");
                restore.Checked=false;marks.Checked=true;
                input.Text="BASHAN";Fit();
                if(!applyLabel.Enabled)throw new Exception("Letter dialog placement "+message.Text);
                var pt=Point.Round(ScreenPoint(label.C));
                Start(view,new MouseEventArgs(MouseButtons.Left,1,pt.X,pt.Y,0));
                if(drag!=1)throw new Exception("Curve hit test");
                MovePointer(view,new MouseEventArgs(MouseButtons.Left,1,pt.X,pt.Y+26,0));EndDrag();
                CaptureLettering(output,"");
                marks.Checked=false;
                CaptureLettering(output,"-result");
                marks.Checked=true;
                foreach(int i in Enumerable.Range(0,level.Items.Count)){level.SelectedIndex=i;view.Refresh();}
                restore.Checked=true;
                var p0=Point.Round(ScreenPoint(data.Center(province)));
                Start(view,new MouseEventArgs(MouseButtons.Left,1,p0.X,p0.Y,0));EndDrag();
                if(repaired.Count==0)throw new Exception("Repair brush");
                UndoBrush();UndoBrush();
                if(repaired.Count>0)throw new Exception("Brush undo");
                restore.Checked=false;UpdatePreview();
                if(!applyLabel.Enabled)throw new Exception("Letter dialog invalid "+message.Text);
                Close();
            }
#endif
        }
#if TEST
        public static void CheckLabelDialog(Project data,string output) {
            using(var dialog=new LetteringDialog(data,745))dialog.CheckDialog(output);
        }
#endif
    }
}

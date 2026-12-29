using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Linq;

namespace Kettler {
    sealed partial class Atlas : Control {
        const int W=Project.W,H=Project.H;
        public Project Data;
        public int Selected,Layer,Tool,Radius=6;
        public int ShadeValue=28, ShadeMode, ShadeStrength=5;
        public bool ClipShade=true, TerrainPreview;
        public Action Appearance;
        public Point ViewCentre {get{return new Point((int)cx,(int)cy);}}
        public void FrameSelected() {
            if(Data==null||Selected<=0)return;
            var bounds=Data.Extent(Selected);
            if(bounds.IsEmpty)return;
            var centre=new Point(bounds.Left+bounds.Width/2,bounds.Top+bounds.Height/2);
            if(bounds.Width>W/2)centre=Data.Center(Selected);
            Zoom=Math.Min(8,Math.Max(Tool==7?1.5:.75,
                Math.Min(Width*.72/bounds.Width,Height*.68/bounds.Height)));
            Go(centre);
        }
        public bool Labels=true, Borders=true, Restrict;
        public double Zoom=1;
        double cx,cy;
        Point anchor,previous,hover;
        bool moving;
        int source;
        Step line;
        public Action<int> Pick;
        public Action<Point> Place;
        public Action<string> Status;
        public Action Changed;
        readonly int[] colors=new int[65536];
        Bitmap mini;
        readonly Font names=new Font("Segoe UI",9,FontStyle.Bold);
        public Atlas() {
            DoubleBuffered=true; ResizeRedraw=true; TabStop=true;
            BackColor=Color.FromArgb(18,34,47);
            Cursor=Cursors.Cross;
        }
        protected override void Dispose(bool disposing) {
            if(disposing){names.Dispose();if(mini!=null)mini.Dispose();}
            base.Dispose(disposing);
        }
        double LeftX {get{return cx-Width/(2*Zoom);}}
        double TopY {get{return cy-Height/(2*Zoom);}}
        public Point Pixel(Point p) {return new Point((int)Math.Floor(LeftX+p.X/Zoom),(int)Math.Floor(TopY+p.Y/Zoom));}
        Point ScreenAt(int x,int y) {return new Point((int)((x-LeftX)*Zoom),(int)((y-TopY)*Zoom));}
        public void Go(Point p) { cx=Math.Max(0,Math.Min(W-1,p.X)); cy=Math.Max(0,Math.Min(H-1,p.Y)); Invalidate(); }
        public void Fit() {Zoom=Math.Max(.01,Math.Min(Width/(double)W,Height/(double)H)); Go(new Point(W/2,H/2));}
        public void ScaleBy(double factor,Point cursor) {
            double x=LeftX+cursor.X/Zoom, y=TopY+cursor.Y/Zoom;
            Zoom=Math.Min(24,Math.Max(.025,Zoom*factor));
            Go(new Point((int)(x+(Width/2-cursor.X)/Zoom),(int)(y+(Height/2-cursor.Y)/Zoom)));
        }
        protected override void OnMouseWheel(MouseEventArgs e) {
            if(Data!=null&&line==null&&drag<0)ScaleBy(e.Delta>0?1.35:1/1.35,e.Location);
        }
        static int HashColor(string text) {
            int hash=17;
            foreach(char c in text)hash=unchecked((hash^c)*16777619);
            return ((89+(hash&119))<<16)|((101+((hash>>8)&119))<<8)|(90+((hash>>16)&119));
        }
        public static int TerrainColor(string terrain) {
            switch(terrain) {
                case "plains":return 0xB6C787;
                case "mountain":case "mountains":return 0xB89376;
                case "forest":return 0x68996E;
                case "desert":return 0xDAC086;
                case "marsh":return 0x709B92;
                default:return HashColor(terrain);
            }
        }
        public void RefreshColors() {
            if(Data==null)return;
            for(int i=0;i<colors.Length;i++)colors[i]=0x223946;
            foreach(var pair in Data.Provinces) {
                int id=pair.Key; if(id==0)continue;
                Node n=pair.Value; var s=Data.At(id);
                string terrain=n.Read("terrain");
                bool water=terrain=="ocean"||terrain=="sea"||terrain=="river"||terrain=="lake";
                int color=water?0x30617A:0x9EAB99;
                if(Layer==5)color=HashColor(id.ToString());
                else if(!water) {
                    switch(Layer) {
                        case 0: if(s.Owner!="")color=HashColor(s.Owner);break;
                        case 1: if(s.Control!="")color=HashColor(s.Control);break;
                        case 2: color=HashColor(s.Value(n,"culture"));break;
                        case 3: color=HashColor(s.Value(n,"religion"));break;
                        case 4: color=TerrainColor(terrain);break;
                        case 6: color=HashColor(s.Value(n,"goods"));break;
                    }
                }
                colors[id]=color;
            }
            if(mini!=null)mini.Dispose();
            mini=Render(224,86,0,0,W/224.0,H/86.0,false);
            Invalidate();
        }
        Bitmap Render(int w,int h,double left,double top,double dx,double dy,bool detail) {
            var image=new Bitmap(w,h,PixelFormat.Format32bppRgb);
            var buffer=new int[w*h];
            var pixels=Data.Pixels;
            int[] columns=new int[w];
            for(int x=0;x<w;x++)columns[x]=(int)Math.Floor(left+x*dx);
            for(int y=0;y<h;y++) {
                int yy=(int)Math.Floor(top+y*dy);
                if(y>0&&detail&&Zoom<10&&delta.Count==0&&yy==(int)Math.Floor(top+(y-1)*dy)) {
                    Array.Copy(buffer,(y-1)*w,buffer,y*w,w);
                    continue;
                }
                for(int x=0;x<w;x++) {
                    int xx=columns[x],outIndex=y*w+x;
                    if(!Project.Inside(xx,yy)){buffer[outIndex]=0x12222F;continue;}
                    int k=yy*W+xx,id=pixels[k],rgb=colors[id];
                    if(detail) {
                        if(Layer==7 && Zoom>=.65) {
                            int intensity=255-Data.Shade(k)*4;
                            rgb=(intensity<<16)|(intensity<<8)|intensity;
                            if(Tool==7&&ClipShade&&id!=Selected)rgb=0x12212B+((rgb&0xFCFCFC)>>2);
                        } else if(Selected==id&&id!=0&&Tool!=BorderTool&&!TerrainPreview)rgb=0xFFCE69;
                        bool outline=Tool==BorderTool||Tool==7||TerrainPreview;
                        if(outline&&id==Selected&&id!=0&&Zoom>=.24&&
                            ((xx>0&&pixels[k-1]!=id)||(yy>0&&pixels[k-W]!=id)||(xx+1<W&&pixels[k+1]!=id)||(yy+1<H&&pixels[k+W]!=id)))
                            rgb=0xFFE09A;
                        else if(Borders && Zoom>=.24 && ((xx>0&&pixels[k-1]!=id)||(yy>0&&pixels[k-W]!=id)))
                            rgb=Selected==id&&Tool!=BorderTool?0xFFF0B7:0x273A40;
                        ushort replacement;
                        if(delta.Count>0 && delta.TryGetValue(k,out replacement)){
                            bool stripe=((x+y)%10)<3;
                            rgb=Tool==BorderTool&&replacement==b?(stripe?0xFFCE94:0xD56642):(stripe?0xBAF8F3:0x148C98);
                        }
                        if(Zoom>=10 && (x>0&&columns[x-1]!=xx || (int)Math.Floor(top+(y-1)*dy)!=yy))
                            rgb=(rgb&0xFEFEFE)>>1;
                    }
                    buffer[outIndex]=rgb;
                }
            }
            var bits=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);
            Marshal.Copy(buffer,0,bits.Scan0,buffer.Length); image.UnlockBits(bits);
            return image;
        }
        void Caption(Graphics g,string value,Point p,bool active) {
            var size=TextRenderer.MeasureText(value,names);
            var r=new Rectangle(p.X-size.Width/2-2,p.Y-size.Height/2,size.Width+4,size.Height);
            using(var bg=new SolidBrush(active?Color.FromArgb(255,230,161):Color.FromArgb(128,21,36,45)))g.FillRectangle(bg,r);
            TextRenderer.DrawText(g,value,names,r,active?Color.FromArgb(31,40,41):Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        Rectangle Overview {get{return new Rectangle(16,Height-102,224,86);}}
        protected override void OnPaint(PaintEventArgs e) {
            var g=e.Graphics;
            if(Data==null) {
                TextRenderer.DrawText(g,L.T("K E T T L E R\r\n\r\nOtwórz scenariusz FTG, aby rozpocząć","K E T T L E R\r\n\r\nOpen an FTG map or scenario to begin"),names,ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
                return;
            }
            if(Width<1||Height<1)return;
            try {using(var view=Render(Width,Height,LeftX,TopY,1/Zoom,1/Zoom,true))g.DrawImageUnscaled(view,0,0);}
            catch(Exception ex){Caption(g,ex.Message,new Point(Width/2,Height/2),true);return;}
            if(Labels && Zoom>=.38 && line==null && !Drawing) {
                var occupied=new List<Rectangle>();
                foreach(var id in Data.Provinces.Keys.OrderBy(i=>i==Selected?0:1)) {
                    if(id==0)continue;
                    var point=Data.Center(id); var pos=ScreenAt(point.X,point.Y);
                    if(!ClientRectangle.Contains(pos))continue;
                    string label=Layer==5?id.ToString():Data.Name(id);
                    if(label=="")continue;
                    if(Zoom<1&&id!=Selected) {
                        var state=Data.At(id);
                        if(state.City==null||state.City.Read("capital")!="yes")continue;
                        label=state.Owner;
                    }
                    if(id==Selected && Tool>=2)continue;
                    var r=new Rectangle(pos.X-label.Length*4-7,pos.Y-11,label.Length*8+14,22);
                    if(occupied.Any(a=>a.IntersectsWith(r)))continue;
                    occupied.Add(r); Caption(g,label,pos,id==Selected);
                }
            }
            if(Tool>=2&&Tool<=6&&Data.Provinces.ContainsKey(Selected)) {
                var n=Data.Provinces[Selected];
                foreach(var key in new[]{new[]{"city","army","port","manufactory","center"}[Tool-2]}) {
                    int x,y;
                    if(int.TryParse(n.PathValue("gfx."+key+".x"),out x)&&int.TryParse(n.PathValue("gfx."+key+".y"),out y))
                        Caption(g,L.Position(Tool-2),ScreenAt(x,y),true);
                }
            }
            Overlay(g);
            if(mini!=null&&ShowOverview&&!Drawing) {
                var r=Overview;
                g.DrawImageUnscaled(mini,r.Location);
                g.DrawRectangle(Pens.White,r);
                var saved=g.Save(); g.SetClip(r);
                g.DrawRectangle(Pens.Gold,r.X+(int)(LeftX*r.Width/W),r.Y+(int)(TopY*r.Height/H),Math.Max(2,(int)(Width/Zoom*r.Width/W)),Math.Max(2,(int)(Height/Zoom*r.Height/H)));
                g.Restore(saved);
            }
            Caption(g,Math.Round(Zoom*100)+" %",new Point(Width-54,Height-28),false);
            if(Layer==7&&Zoom<.65)Caption(g,L.T("Cieniowanie od skali 65%","Shading is visible at 65% zoom or above"),new Point(Width/2,28),true);
            if((Tool==1||Tool==7)&&!moving&&ClientRectangle.Contains(hover)) {
                int r=Math.Max(2,(int)((Radius+.5)*Zoom));
                if(Square){g.DrawRectangle(Pens.Black,hover.X-r-1,hover.Y-r-1,2*r+2,2*r+2);g.DrawRectangle(Pens.White,hover.X-r,hover.Y-r,2*r,2*r);return;}
                g.DrawEllipse(Pens.Black,hover.X-r-1,hover.Y-r-1,2*r+2,2*r+2);
                g.DrawEllipse(Pens.White,hover.X-r,hover.Y-r,2*r,2*r);
            }
        }
        void Stamp(Point p) {
            StampAt(p,(x,y)=>{
                if(!Project.Inside(x,y))return;
                int k=y*W+x;
                if(line.Shading?(!ClipShade||Data.Pixels[k]==Selected):(!Restrict||Data.Pixels[k]==source))Data.Paint(line,k);
            });
        }
        protected override void OnMouseLeave(EventArgs e) {
            base.OnMouseLeave(e);hover=new Point(-1,-1);Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e); Focus();
            if(Data==null||line!=null||drag>=0)return;
            if(e.Button!=MouseButtons.Left) {moving=true;anchor=e.Location;Capture=true;return;}
            var r=Overview;
            if(ShowOverview&&!Drawing&&r.Contains(e.Location)) {Go(new Point((e.X-r.X)*W/r.Width,(e.Y-r.Y)*H/r.Height));return;}
            var p=Pixel(e.Location);
            if(!Project.Inside(p.X,p.Y))return;
            int id=Data.Pixels[p.Y*W+p.X];
            if(HasDraft&&ModifierKeys==Keys.Control)return;
            if(Tool==0||ModifierKeys==Keys.Control) {
                if(Data.Provinces.ContainsKey(id)&&id!=0) {
                    Pick(id);
                    if(Tool==0&&Selected==id&&e.Clicks==2&&Appearance!=null)Appearance();
                }
                return;
            }
            if(Tool>=2&&Tool<=6){Place(p);return;}
            if(Tool==7 && Zoom<.65){Zoom=1;Go(p);return;}
            if(Selected<=0||!Data.Provinces.ContainsKey(Selected))return;
            if(IsShape){ShapeDown(p,e.Location);return;}
            if(Tool==7&&ClipShade&&id!=Selected) {
                Status(L.T("Maluj wewnątrz żółtego obrysu. Ctrl + klik zmienia prowincję.","Paint inside the gold outline. Ctrl + click selects a province."));return;
            }
            line=new Step{Ink=(ushort)(Tool==7?63-ShadeValue:Selected),Shading=Tool==7,
                ShadeDelta=Tool==7&&ShadeMode!=2?(ShadeMode==0?-ShadeStrength:ShadeStrength):0};
            source=id;Capture=true;previous=p;
            Stamp(p); Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            if(Data==null)return;
            hover=e.Location;
            if(moving){Go(new Point((int)Math.Round(cx+(anchor.X-e.X)/Zoom),(int)Math.Round(cy+(anchor.Y-e.Y)/Zoom)));anchor=e.Location;return;}
            var p=Pixel(e.Location);
            if(!Project.Inside(p.X,p.Y))return;
            if(Tool==BorderTool&&!HasDraft) {
                Point first,last;ushort u,v;
                if(NearestEdge(p,out first,out last,out u,out v)) {
                    Cursor=Cursors.Hand;
                    Status(Data.Name(u)+"   ↔   "+Data.Name(v)+L.T("     •     Przeciągnij, aby zmienić granicę","     •     Drag to reshape this border"));
                    return;
                }
                Cursor=Cursors.Cross;
            }
            if(drag>=0)DragPoint(p);
            if(line!=null) {
                foreach(var q in Segment(previous,p))Stamp(q);
                previous=p;
            }
            if(Tool==1||Tool==7||HasDraft&&Tool!=BorderTool&&drag<0)Invalidate();
            int id=Data.Pixels[p.Y*W+p.X];
            Status("X "+p.X+"    Y "+p.Y+"      "+(Data.Provinces.ContainsKey(id)?"ID "+id+"   "+Data.Name(id)+"   "+Data.At(id).Owner:"Terra incognita"));
        }
        public void EndStroke() {
            moving=false;drag=-1;Invalidate();
            if(line==null)return;
            bool edited=line.OldPixels.Count>0;Data.Finish(line);line=null;if(edited){Changed();RefreshColors();}
        }
        protected override void OnMouseCaptureChanged(EventArgs e) {base.OnMouseCaptureChanged(e);if(!Capture)EndStroke();}
        protected override void OnMouseUp(MouseEventArgs e) {if(drag>=0)DragPoint(Pixel(e.Location));base.OnMouseUp(e);EndStroke();Capture=false;}
    }
}

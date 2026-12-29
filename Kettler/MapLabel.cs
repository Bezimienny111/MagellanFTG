using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Kettler {
    // All coordinates and dimensions are in full resolution map pixels.
    sealed class MapLabel {
        public string Text="", Family="Times New Roman";
        public float Height=10, Gap=3;
        public int Tone=63;
        public PointF A,C,B;
        public Dictionary<int,byte> Mask=new Dictionary<int,byte>();
        public MapLabel Copy() {return (MapLabel)MemberwiseClone();}
        public PointF At(float t) {
            float s=1-t;
            return new PointF(s*s*A.X+2*s*t*C.X+t*t*B.X,s*s*A.Y+2*s*t*C.Y+t*t*B.Y);
        }
        public static float Distance(PointF a,PointF b) {
            double x=b.X-a.X,y=b.Y-a.Y;
            return (float)Math.Sqrt(x*x+y*y);
        }
        public void Straighten(){ C=new PointF((A.X+B.X)/2,(A.Y+B.Y)/2); }
        public void Line(float x,float y,float angle,float length) {
            float dx=(float)Math.Cos(angle)*length/2,dy=(float)Math.Sin(angle)*length/2;
            A=new PointF(x-dx,y-dy);B=new PointF(x+dx,y+dy);Straighten();
        }

        // Measure the actual outline of H rather than interpreting points as pixels.
        static GraphicsPath Glyph(FontFamily face,string text) {
            var path=new GraphicsPath();
            path.AddString(text,face,(int)FontStyle.Regular,160,PointF.Empty,StringFormat.GenericTypographic);
            return path;
        }
        public float Draw(bool measure=false) {
            if(!measure)Mask=new Dictionary<int,byte>();
            var chars=StringInfo.GetTextElementEnumerator(Text.Trim().Normalize().ToUpperInvariant());
            var glyphs=new List<GraphicsPath>();
            var widths=new List<float>();
            using(var face=new FontFamily(Family))
            using(var cap=Glyph(face,"H"))
            using(var outline=new GraphicsPath(FillMode.Winding)) {
                var h=cap.GetBounds();
                float scale=Height/h.Height;
                try {
                    while(chars.MoveNext()) {
                        string c=chars.GetTextElement();
                        var glyph=Glyph(face,c);glyphs.Add(glyph);
                        widths.Add(string.IsNullOrWhiteSpace(c)?Height*.52f:glyph.GetBounds().Width*scale);
                    }
                    float width=widths.Sum()+Math.Max(0,glyphs.Count-1)*Gap;
                    if(measure)return width;
                    var lengths=new float[201];
                    for(int i=1;i<=200;i++)lengths[i]=lengths[i-1]+Distance(At((i-1)/200f),At(i/200f));
                    if(width>lengths[200])throw new InvalidDataException(L.T("Wydłuż linię lub zmniejsz litery.","Extend the line or reduce letter size."));
                    float at=(lengths[200]-width)/2;
                    int j=1;
                    for(int i=0;i<glyphs.Count;i++) {
                        var glyph=glyphs[i];
                        float mid=at+widths[i]/2;at+=widths[i]+Gap;
                        if(glyph.PointCount==0)continue;
                        while(j<200&&lengths[j]<mid)j++;
                        float t=(j-1+(mid-lengths[j-1])/Math.Max(.0001f,lengths[j]-lengths[j-1]))/200;
                        var point=At(t);var l=At(t-.001f);var r=At(t+.001f);
                        var b=glyph.GetBounds();
                        using(var m=new Matrix()) {
                            m.Translate(point.X,point.Y);
                            m.Rotate((float)(180*Math.Atan2(r.Y-l.Y,r.X-l.X)/Math.PI));
                            m.Scale(scale,scale);
                            m.Translate(-b.Left-b.Width/2,-h.Top-h.Height/2);
                            glyph.Transform(m);
                        }
                        outline.AddPath(glyph,false);
                    }
                    if(outline.PointCount==0)throw new InvalidDataException(L.T("Wpisz nazwę.","Enter a name."));
                    Raster(outline);
                    return width;
                } finally {foreach(var path in glyphs)path.Dispose();}
            }
        }
        void Raster(GraphicsPath outline) {
            var rect=Rectangle.Inflate(Rectangle.Truncate(outline.GetBounds()),2,2);
            if(rect.Left<0||rect.Top<0||rect.Right>Project.W||rect.Bottom>Project.H||rect.Width*rect.Height>600000)
                throw new InvalidDataException(L.T("Napis poza mapą lub zbyt duży.","Label outside map or too large."));
            const int s=4;
            using(var bitmap=new Bitmap(rect.Width*s,rect.Height*s,PixelFormat.Format32bppArgb)) {
                using(var g=Graphics.FromImage(bitmap)) {
                    g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.Half;
                    g.ScaleTransform(s,s);g.TranslateTransform(-rect.X,-rect.Y);
                    g.FillPath(Brushes.Black,outline);
                }
                var bits=bitmap.LockBits(new Rectangle(0,0,bitmap.Width,bitmap.Height),ImageLockMode.ReadOnly,bitmap.PixelFormat);
                var pixels=new byte[bits.Stride*bits.Height];
                Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);bitmap.UnlockBits(bits);
                for(int y=0;y<rect.Height;y++)for(int x=0;x<rect.Width;x++) {
                    int coverage=0;
                    for(int dy=0;dy<s;dy++)for(int dx=0;dx<s;dx++)
                        coverage+=pixels[(y*s+dy)*bits.Stride+(x*s+dx)*4+3];
                    coverage=(coverage+8)/16;
                    if(coverage>0)Mask[(rect.Top+y)*Project.W+rect.Left+x]=(byte)coverage;
                }
            }
        }
    }

    sealed partial class Project {
        public Dictionary<string,Point> Objects(int id) {
            var points=new Dictionary<string,Point>();
            foreach(string kind in new[]{"city","army","port","manufactory","terrain","terrain1","terrain2","terrain3","terrain4"}) {
                var n=Provinces[id].Get("gfx");
                var v=n==null?null:n.Get(kind);
                if(v!=null&&Inside(v.Number("x"),v.Number("y")))points[kind]=new Point(v.Number("x"),v.Number("y"));
            }
            return points;
        }
        public bool OnLand(int id,int x,int y) {return Inside(x,y)&&Pixels[y*W+x]==id;}
        public bool Inset(int id,int x,int y,int r) {
            return OnLand(id,x,y)&&OnLand(id,x-r,y)&&OnLand(id,x+r,y)&&OnLand(id,x,y-r)&&OnLand(id,x,y+r)
                &&OnLand(id,x-1,y-1)&&OnLand(id,x+1,y+1)&&OnLand(id,x-1,y+1)&&OnLand(id,x+1,y-1);
        }
        public string Collision(int id,MapLabel label,out bool outside) {
            var points=Objects(id);
            bool margin=false;string hit=null;
            foreach(int k in label.Mask.Keys) {
                int x=k%W,y=k/W;
                if(!OnLand(id,x,y)) {
                    outside=true;return L.T("Napis wychodzi poza prowincję.","Label crosses the province border.");
                }
                if(!Inset(id,x,y,2))margin=true;
                foreach(var pair in points)
                    if(Math.Abs(pair.Value.X-x)<=10&&Math.Abs(pair.Value.Y-y)<=9)hit=pair.Key;
            }
            outside=false;
            if(hit!=null)return L.T("Możliwa kolizja z ikoną ","Possible icon overlap with ")+IconName(hit);
            return margin?L.T("Blisko granicy (< 2 px).","Near border (< 2 px)."):"";
        }
        public static string IconName(string key) {
            int i=Array.IndexOf(new[]{"city","army","port","manufactory"},key);
            return i<0?L.T("teren","terrain"):L.Position(i);
        }

        // Score interior strips at multiple angles. Check the actual ink mask
        // before accepting a candidate, including detached marks on capitals.
        public void FitLabel(int id,MapLabel label,Dictionary<int,byte> repaired=null) {
            var box=Extent(id);
            if(box.IsEmpty)throw new InvalidOperationException(L.T("Najpierw namaluj obszar.","Paint the province first."));
            var objects=Objects(id).Values.ToArray();
            int step=Math.Max(2,Math.Max(box.Width,box.Height)/42);
            float max=label.Height,gap=label.Gap;
            var center=Center(id);
            label.Line(center.X,center.Y,0,Math.Max(40,box.Width*.7f));
            if(string.IsNullOrWhiteSpace(label.Text))return;
            double best=double.MinValue;
            MapLabel choice=null;
            for(float size=max;size>=5;size=Math.Max(4,size-(size>8?2:1))) {
                label.Height=size;label.Gap=gap*size/max;
                float length=label.Draw(true)+3;
                if(length>Math.Sqrt(box.Width*box.Width+box.Height*box.Height))continue;
                int radius=(int)Math.Ceiling(size/2+1);
                for(int a=-6;a<6;a++) {
                    float angle=(float)(a*Math.PI/12),dx=(float)Math.Cos(angle),dy=(float)Math.Sin(angle);
                    for(int y=box.Top;y<box.Bottom;y+=step)for(int x=box.Left;x<box.Right;x+=step) {
                        if(!Inset(id,x,y,2))continue;
                        double score=size*6-Math.Abs(a)*.9-MapLabel.Distance(new Point(x,y),new Point(box.X+box.Width/2,box.Y+box.Height/2))*.04;
                        if(score<=best)continue;
                        bool valid=true,icon=false;
                        bool dark=false;
                        for(float t=-length/2;t<=length/2;t+=2) {
                            int u=(int)Math.Round(x+dx*t),v=(int)Math.Round(y+dy*t);
                            if(!Inset(id,u,v,radius)){valid=false;break;}
                            foreach(var pt in objects)if(Math.Abs(pt.X-u)<radius+10&&Math.Abs(pt.Y-v)<radius+9)icon=true;
                            if(!dark)for(int offset=-radius;offset<=radius;offset++) {
                                int px=(int)Math.Round(u-dy*offset),py=(int)Math.Round(v+dx*offset);
                                int k=py*W+px;
                                if(Inside(px,py)&&Ground(k)>=45&&(repaired==null||!repaired.ContainsKey(k))) {
                                    dark=true;break;
                                }
                            }
                        }
                        if(!valid)continue;
                        score-=(icon?37:0)+(dark?42:0);
                        if(score<=best)continue;
                        var trial=label.Copy();trial.Line(x,y,angle,length);trial.Draw();
                        if(trial.Mask.Keys.Any(k=>Pixels[k]!=id))continue;
                        best=score;choice=trial;
                    }
                }
                if(best>=(size-1)*6)break;
            }
            label.Height=choice==null?max:choice.Height;label.Gap=choice==null?gap:choice.Gap;
            if(choice!=null){label.A=choice.A;label.B=choice.B;label.C=choice.C;}
        }
    }
}

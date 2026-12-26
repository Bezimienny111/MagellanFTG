using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Kettler {
    // All points are stored in native map coordinates. A shared edge follows
    // pixel corners, while brush paths and polygon vertices use pixel centres.
    sealed partial class Atlas {
        public const int BorderTool=8, PathTool=9, PolygonTool=10;
        public int Reach=48;
        public bool Square, ShowOverview=true;
        public Action PreviewChanged;
        public bool IsShape {get{return Tool>=BorderTool;}}
        public bool Drawing {get{return IsShape||Tool==1||Tool==7;}}
        public bool HasDraft {get{return nodes.Count>0;}}
        public bool CanCommit {get{return delta.Count>0&&problem=="";}}
        public string PreviewInfo {
            get {
                if(problem!="")return problem;
                if(!HasDraft)return "";
                if(Tool==BorderTool)return Data.Name(a)+"  ↔  "+Data.Name(b)+"\r\nID "+a+"  /  "+b+"     •     "+delta.Count+" px";
                return nodes.Count+L.T(" pkt"," pts")+"     •     "+delta.Count+" px";
            }
        }
        readonly List<Point> nodes=new List<Point>(), edge=new List<Point>(), bent=new List<Point>();
        readonly List<int> grips=new List<int>();
        readonly Dictionary<int,ushort> delta=new Dictionary<int,ushort>();
        int drag=-1;
        Point down,original;
        ushort a,b;
        string problem="";
        Point View(Point p) {
            double shift=Tool==BorderTool?0:.5;
            return new Point((int)Math.Round((p.X+shift-LeftX)*Zoom),(int)Math.Round((p.Y+shift-TopY)*Zoom));
        }
        static readonly Point[] directions={new Point(1,0),new Point(-1,0),new Point(0,-1),new Point(0,1)};
        // Return the two province IDs on either side of a unit edge.
        bool PairAt(Point p,Point q,out ushort left,out ushort right) {
            int x=Math.Min(p.X,q.X),y=Math.Min(p.Y,q.Y);
            left=right=0;
            if(x<1||y<1||x>=W||y>=H)return false;
            int k=y*W+x;
            left=Data.Pixels[k];right=Data.Pixels[k-(p.X==q.X?1:W)];
            return left!=right&&left!=0&&right!=0&&left<10000&&right<10000;
        }
        bool NearestEdge(Point hit,out Point start,out Point end,out ushort one,out ushort two) {
            one=two=0;
            int range=Math.Max(1,Math.Min(16,(int)Math.Ceiling(9/Zoom)));
            double best=(range+.5)*(range+.5);
            start=end=Point.Empty;
            for(int y=hit.Y-range;y<=hit.Y+range;y++)for(int x=hit.X-range;x<=hit.X+range;x++)
                for(int d=0;d<2;d++) {
                    var p=new Point(x,y);var q=new Point(x+d,y+1-d);
                    ushort u,v;
                    if(!PairAt(p,q,out u,out v))continue;
                    double dx=x+d*.5-hit.X-.5,dy=y+(1-d)*.5-hit.Y-.5,dist=dx*dx+dy*dy;
                    if(dist>=best)continue;
                    best=dist;start=p;end=q;one=u;two=v;
                }
            return start!=end;
        }
        bool StartBorder(Point hit) {
            Point start,end;
            if(!NearestEdge(hit,out start,out end,out a,out b))return false;
            var seen=new HashSet<Point>{start,end};
            var first=Follow(start,seen);
            first.Reverse();edge.AddRange(first);
            int mid=edge.Count;
            edge.Add(start);edge.Add(end);
            edge.AddRange(Follow(end,seen));
            if(edge.Count<3){edge.Clear();return false;}
            mid=Math.Max(1,Math.Min(mid,edge.Count-2));
            foreach(int i in new[]{0,mid/2,mid,(mid+edge.Count-1)/2,edge.Count-1}.Distinct()) {
                grips.Add(i);nodes.Add(edge[i]);
                if(i==mid)drag=nodes.Count-1;
            }
            return true;
        }
        List<Point> Follow(Point head,HashSet<Point> seen) {
            var result=new List<Point>();
            for(int i=0;i<Reach;i++) {
                Point next=Point.Empty;int count=0;
                foreach(Point dir in directions) {
                    var test=new Point(head.X+dir.X,head.Y+dir.Y);
                    ushort u,v;
                    if(!seen.Contains(test)&&PairAt(head,test,out u,out v)&&((a==u&&b==v)||(a==v&&b==u))) {
                        next=test;count++;
                    }
                }
                if(count!=1)break;
                seen.Add(next);result.Add(next);head=next;
            }
            return result;
        }
        void Bend() {
            bent.Clear();
            for(int j=1;j<grips.Count;j++) {
                int i0=grips[j-1],i1=grips[j];
                Point f=nodes[j-1],t=nodes[j];
                for(int i=i0;i<i1;i++) {
                    double u=(i-i0)/(double)(i1-i0);
                    u=u*u*(3-2*u);
                    bent.Add(new Point(edge[i].X+(int)Math.Round((f.X-edge[i0].X)*(1-u)+(t.X-edge[i1].X)*u),
                        edge[i].Y+(int)Math.Round((f.Y-edge[i0].Y)*(1-u)+(t.Y-edge[i1].Y)*u)));
                }
            }
            bent.Add(edge.Last());
        }
        // Insert into the closest segment, including the closing edge of a polygon.
        int InsertionPoint(Point point) {
            double best=double.MaxValue;
            int result=nodes.Count;
            for(int i=1;i<nodes.Count+(Tool==PolygonTool?1:0);i++) {
                Point x=nodes[i-1],y=nodes[i%nodes.Count];
                double dx=y.X-x.X,dy=y.Y-x.Y;
                double t=((point.X-x.X)*dx+(point.Y-x.Y)*dy)/Math.Max(1,dx*dx+dy*dy);
                t=Math.Min(1,Math.Max(0,t));
                double ex=x.X+t*dx-point.X,ey=x.Y+t*dy-point.Y;
                if(ex*ex+ey*ey<best){best=ex*ex+ey*ey;result=i;}
            }
            return result;
        }
        void ShapeDown(Point p,Point screen) {
            problem="";drag=-1;
            int inset=Tool==BorderTool?1:0;
            double best=100;
            for(int i=inset;i<nodes.Count-inset;i++) {
                Point v=View(nodes[i]);int dx=v.X-screen.X,dy=v.Y-screen.Y;
                if(dx*dx+dy*dy<best){best=dx*dx+dy*dy;drag=i;}
            }
            if(ModifierKeys==Keys.Alt && Tool!=BorderTool) {
                if(drag>=0) {
                    nodes.RemoveAt(drag);drag=-1;
                    if(nodes.Count==0)CancelDraft();else Preview();
                }
                return;
            }
            if(drag<0) {
                if(Tool==BorderTool) {
                    if(HasDraft) {
                        if(delta.Count>0){Status(L.T("Zastosuj lub anuluj bieżący odcinek.","Apply or cancel the current segment."));return;}
                        CancelDraft();
                    }
                    if(!StartBorder(p)) {
                        problem=L.T("Kliknij bliżej wspólnej granicy.","Click closer to a shared border.");
                        Notify();return;
                    }
                } else {
                    if(nodes.Count==0)source=Data.Pixels[p.Y*W+p.X];
                    drag=nodes.Count>=2&&ModifierKeys==Keys.Shift?InsertionPoint(p):nodes.Count;
                    nodes.Insert(drag,p);
                }
            }
            original=nodes[drag];down=p;Capture=true;Preview();
        }
        void DragPoint(Point p) {
            if(drag<0)return;
            var next=new Point(Math.Max(0,Math.Min(W-1,original.X+p.X-down.X)),Math.Max(0,Math.Min(H-1,original.Y+p.Y-down.Y)));
            if(nodes[drag]==next)return;
            nodes[drag]=next;Preview();
        }
        void Notify() {Invalidate();if(PreviewChanged!=null)PreviewChanged();}
        public void CancelDraft() {
            drag=-1;nodes.Clear();edge.Clear();bent.Clear();grips.Clear();delta.Clear();problem="";Notify();
        }
        public void RemovePoint() {
            if(Tool==BorderTool||nodes.Count<=1){CancelDraft();return;}
            drag=-1;nodes.RemoveAt(nodes.Count-1);Preview();
        }
        public void CommitDraft() {
            if(!CanCommit)return;
            string title=Tool==BorderTool?"Przesunięcie granicy":Tool==PathTool?"Linia":"Wielokąt";
            Data.CommitShape(delta,title);CancelDraft();RefreshColors();Changed();
        }
        void Mark(int x,int y) {
            if(!Project.Inside(x,y))return;
            int k=y*W+x;
            ushort id=Data.Pixels[k];
            if(Tool==BorderTool) {
                if(id==a||id==b)delta[k]=id==a?b:a;
            } else if(id!=Selected&&(!Restrict||id==source))delta[k]=(ushort)Selected;
        }
        // Even-odd scan conversion of the area between the old and new edge.
        // On a bend, pixels from provinces other than the two participants stay put.
        void Fill(List<Point> path) {
            int min=path.Min(p=>p.Y),max=path.Max(p=>p.Y);
            if((long)(max-min)*(path.Max(p=>p.X)-path.Min(p=>p.X))>2000000L) {
                problem=L.T("Zmniejsz obszar podglądu.","Reduce the preview area.");return;
            }
            var xs=new List<double>();
            for(int y=min;y<max;y++) {
                xs.Clear();Point prev=path.Last();
                foreach(Point cur in path) {
                    if((prev.Y>y)!=(cur.Y>y))xs.Add(prev.X+(y+.5-prev.Y)*(cur.X-prev.X)/(cur.Y-prev.Y));
                    prev=cur;
                }
                xs.Sort();
                for(int i=1;i<xs.Count;i+=2)
                    for(int x=(int)Math.Ceiling(xs[i-1]-.5);x<xs[i]-.5;x++)Mark(x,y);
            }
        }
        static IEnumerable<Point> Segment(Point p,Point q) {
            int dx=q.X-p.X,dy=q.Y-p.Y,len=Math.Max(Math.Abs(dx),Math.Abs(dy));
            for(int i=1;i<=len;i++)yield return new Point(p.X+(int)Math.Round(dx*i/(double)len),p.Y+(int)Math.Round(dy*i/(double)len));
        }
        void StampAt(Point p,Action<int,int> put) {
            int r=Radius;
            for(int y=-r;y<=r;y++) {
                int span=Square?r:(int)Math.Sqrt(r*r-y*y);
                for(int x=-span;x<=span;x++)put(p.X+x,p.Y+y);
            }
        }
        public void Preview() {
            if(!HasDraft)return;
            delta.Clear();problem="";
            if(Tool!=BorderTool)source=Data.Pixels[nodes[0].Y*W+nodes[0].X];
            if(Tool==BorderTool) {
                Bend();Fill(edge.Concat(bent.AsEnumerable().Reverse()).ToList());
            } else if(Tool==PolygonTool && nodes.Count>=3)Fill(nodes);
            else if(Tool==PathTool&&nodes.Count>=2) {
                long cost=0;
                for(int i=1;i<nodes.Count;i++) {
                    Point from=nodes[i-1],to=nodes[i];
                    cost+=(long)(Math.Abs(from.X-to.X)+Math.Abs(from.Y-to.Y)+1)*(2*Radius+1)*(2*Radius+1);
                    if(cost>16000000) {delta.Clear();problem=L.T("Skróć linię lub zmniejsz promień.","Shorten the line or reduce the radius.");break;}
                    StampAt(from,Mark);
                    foreach(var q in Segment(from,to))StampAt(q,Mark);
                }
            }
            if(delta.Count==0&&Tool!=BorderTool&&Restrict&&source==Selected&&nodes.Count>1&&problem=="")
                problem=L.T("Zacznij na innym ID lub wyłącz maskę.","Start on another ID or disable the mask.");
            Notify();
        }
        // Show a few starting points on the selected outline before the first drag.
        // Each candidate is on an actual shared edge at native pixel resolution.
        void ShowHandles(Graphics g) {
            if(Zoom<.75||Selected<=0)return;
            int left=Math.Max(1,(int)LeftX),top=Math.Max(1,(int)TopY);
            int right=Math.Min(W-1,(int)(LeftX+Width/Zoom)),bottom=Math.Min(H-1,(int)(TopY+Height/Zoom));
            var dots=new List<Point>();
            for(int y=top;y<bottom&&dots.Count<16;y++)for(int x=left;x<right&&dots.Count<16;x++) {
                int k=y*W+x;
                if(Data.Pixels[k]!=Selected)continue;
                int other=0;
                foreach(Point dir in directions) {
                    int neighbour=Data.Pixels[k+dir.X+dir.Y*W];
                    if(neighbour!=Selected&&neighbour>0&&neighbour<10000){other=neighbour;break;}
                }
                if(other==0)continue;
                Point dot=ScreenAt(x,y);
                dot.Offset((int)(Zoom*.5),(int)(Zoom*.5));
                if(dot.X<10||dot.Y<10||dot.X>Width-10||dot.Y>Height-10)continue;
                if(dots.Any(v=>(v.X-dot.X)*(v.X-dot.X)+(v.Y-dot.Y)*(v.Y-dot.Y)<10404))continue;
                dots.Add(dot);
            }
            var prev=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
            foreach(Point d in dots) {
                g.FillEllipse(Brushes.DarkSlateGray,d.X-6,d.Y-6,12,12);
                g.FillEllipse(Brushes.White,d.X-4,d.Y-4,8,8);
            }
            g.SmoothingMode=prev;
        }
        void Overlay(Graphics g) {
            if(!HasDraft&&Tool==BorderTool)ShowHandles(g);
            if(!HasDraft)return;
            if(drag<0&&Tool!=BorderTool&&ClientRectangle.Contains(hover)) {
                using(var guide=new Pen(Color.FromArgb(200,20,45,55),1){DashStyle=DashStyle.Dash}) {
                    g.DrawLine(guide,View(nodes.Last()),hover);
                    if(Tool==PolygonTool&&nodes.Count>1)g.DrawLine(guide,View(nodes[0]),hover);
                }
            }
            var prev=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var back=new Pen(Color.FromArgb(190,21,49,60),4))
            using(var stroke=new Pen(Color.White,1.8f))
            using(var originalPen=new Pen(Color.FromArgb(32,59,76),2){DashStyle=DashStyle.Dash}) {
                if(edge.Count>1)g.DrawLines(originalPen,edge.Select(View).ToArray());
                var path=(Tool==BorderTool?bent:nodes).Select(View).ToList();
                if(Tool==PolygonTool&&path.Count>2)path.Add(path[0]);
                if(path.Count>1) {g.DrawLines(back,path.ToArray());g.DrawLines(stroke,path.ToArray());}
                for(int i=0;i<nodes.Count;i++) {
                    Point v=View(nodes[i]);
                    bool locked=Tool==BorderTool&&(i==0||i==nodes.Count-1);
                    int r=locked?3:5;
                    g.FillEllipse(Brushes.DarkSlateGray,v.X-r-2,v.Y-r-2,r*2+4,r*2+4);
                    g.FillEllipse(locked?Brushes.Silver:i==drag?Brushes.Gold:Brushes.White,v.X-r,v.Y-r,r*2,r*2);
                }
            }
            g.SmoothingMode=prev;
        }
    }
}

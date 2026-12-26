#if TEST
using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;

namespace Kettler {
    sealed partial class Atlas {
        void DragTest(Point start,Point end) {
            var mouse=View(start);var target=View(end);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,mouse.X,mouse.Y,0));
            OnMouseMove(new MouseEventArgs(MouseButtons.Left,0,target.X,target.Y,0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,1,target.X,target.Y,0));
        }
        public void CheckBorder(Action snapshot) {
            var centre=Data.Center(461);
            int k=centre.Y*W+centre.X;
            while(k>0&&Data.Pixels[k]==461)k--;
            var point=new Point(k%W,k/W);
            Zoom=5;Go(point);
            DragTest(point,new Point(point.X-13,point.Y+4));
            if(!CanCommit||a==b||delta.Any(change=>change.Value!=a&&change.Value!=b))throw new Exception("Border preview "+PreviewInfo);
            var prior=delta.Keys.ToDictionary(i=>i,i=>Data.Pixels[i]);
            var expected=delta.ToArray();
            if(prior.Any(e=>e.Value!=a&&e.Value!=b))throw new Exception("Unexpected third ID");
            snapshot();
            int count=Data.Undo.Count;
            CommitDraft();
            if(Data.Undo.Count!=count+1||expected.Any(e=>Data.Pixels[e.Key]!=e.Value))throw new Exception("Commit border");
            Data.Travel(false);
            if(prior.Any(e=>Data.Pixels[e.Key]!=e.Value))throw new Exception("Undo border");
            Data.Travel(true);
            if(expected.Any(e=>Data.Pixels[e.Key]!=e.Value))throw new Exception("Redo border");
            Data.Travel(false);
            Console.WriteLine("OK border handles, preview, two-ID isolation and undo/redo");
        }
        public void CheckPath(bool polygon,Action snapshot) {
            var p=Data.Center(460);Go(p);Zoom=5;
            Point q=new Point(p.X+20,p.Y),r=new Point(p.X+10,p.Y+16);
            Restrict=true;
            DragTest(p,p);DragTest(q,q);DragTest(r,r);
            if(!CanCommit||delta.Keys.Any(k=>Data.Pixels[k]!=source))throw new Exception("Path mask "+PreviewInfo);
            DragTest(q,new Point(q.X+5,q.Y-5));
            if(nodes.Count!=3||nodes[1].X!=q.X+5)throw new Exception("Drag control point");
            snapshot();
            var expected=delta.ToArray();
            CommitDraft();
            if(expected.Any(e=>Data.Pixels[e.Key]!=e.Value))throw new Exception("Path commit");
            Data.Travel(false);
            if(expected.Any(e=>Data.Pixels[e.Key]!=source))throw new Exception("Path undo");
            DragTest(p,p);DragTest(q,q);DragTest(r,r);
            var before=Data.Undo.Count;
            RemovePoint();
            if(nodes.Count!=2||polygon&&CanCommit)throw new Exception("Remove point");
            CancelDraft();
            if(Data.Undo.Count!=before||HasDraft)throw new Exception("Cancel");
            Console.WriteLine("OK "+(polygon?"polygon":"polyline")+" mask, drag, remove, cancel");
            Restrict=false;
        }
    }

    sealed partial class Editor {
        public void PrepareBorderExport(Project data) {
            Attach(data);ShowInTaskbar=false;Opacity=0;Show();Application.DoEvents();
            Switch(true);ChangeView(1,8);
            atlas.CheckBorder(()=>{});
            data.Travel(true);
            Hide();
        }
        void CaptureCheck(string root,string name) {
            using(var bitmap=new Bitmap(Width,Height)) {
                DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));
                bitmap.Save(Path.Combine(root,name+".png"));
            }
        }
        void CheckDrawing(string root) {
            if(L.English)Language();
            ChangeView(1,8);
            atlas.CheckBorder(()=>{CaptureCheck(root,"border-pl");Language();CaptureCheck(root,"border-en");});
            if(!L.English||map.Text!="Map"||scenario.Text!="Scenario")throw new Exception("English switch");
            ChangeView(1,9);atlas.CheckPath(false,()=>CaptureCheck(root,"line"));
            ChangeView(1,10);atlas.CheckPath(true,()=>CaptureCheck(root,"polygon"));
            ChangeView(1,1);CaptureCheck(root,"brush");
            Switch(false);atlas.Zoom=1.35;SelectID(461,true);
            fields["owner"].Text="VEN";
            Language();
            if(!Pending||fields["owner"].Text!="VEN")throw new Exception("Lost field on language switch");
            fields["owner"].Text=initial["owner"];
            Language();CaptureCheck(root,"scenario-en");
            Console.WriteLine("OK PL/EN with pending fields and active drawing");
        }
    }
}
#endif

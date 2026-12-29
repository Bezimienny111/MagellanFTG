#if TEST
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Kettler {
    sealed partial class Atlas {
        public void DoublePick(int province) {
            var pt=Data.Center(province);
            Go(pt);
            var pixel=ScreenAt(pt.X,pt.Y);
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,2,pixel.X,pixel.Y,0));
            OnMouseUp(new MouseEventArgs(MouseButtons.Left,2,pixel.X,pixel.Y,0));
        }
        public void TestShadeMask() {
            if(Tool!=7||!ClipShade)throw new Exception("Shading controls");
            Point pt=Data.Center(Selected);
            int k=pt.Y*W+pt.X;
            while(k>0&&Data.Pixels[k-1]==Selected)k--;
            var hit=new Point(k%W,k/W);Go(hit);Zoom=4;
            int count=Data.Undo.Count;
            byte old=Data.Shade(k);
            ShadeMode=old>50?0:1;
            DragTest(hit,hit);
            if(Data.Undo.Count!=count+1||Data.Undo.Peek().OldPixels.Keys.Any(i=>Data.Pixels[i]!=Selected))throw new Exception("Brush crossed border");
            byte value=Data.Shade(k);
            if(value!=old+(ShadeMode==0?-ShadeStrength:ShadeStrength))throw new Exception("Unexpected brightness");
            Data.Travel(false);
            if(Data.Shade(k)!=old)throw new Exception("Undo relative shading");
            Data.Travel(true);
            if(Data.Shade(k)!=value)throw new Exception("Redo relative shading");
            Data.Travel(false);
        }
    }
    sealed partial class Editor {
        void TestClick(string key) {
            var item=Controls.Find(key,true).OfType<Button>().FirstOrDefault();
            if(item==null||!item.Visible||!item.Enabled)throw new Exception("Missing button "+key);
            item.PerformClick();
        }
        void TestAppearance(string root) {
            if(L.English)Language();
            Switch(false);SelectID(461,true);atlas.Zoom=1.35;
            TestClick("Appearance");
            if(page!=AppearancePage||!mapMode)throw new Exception("Open appearance");
            CaptureCheck(root,"appearance-pl");
            TestClick("Action1");
            if(atlas.Tool!=Atlas.BorderTool)throw new Exception("Move tool");
            CaptureCheck(root,"handles-pl");
            TestClick("Back");
            if(atlas.Zoom!=1.35)throw new Exception("Zoom restore");
            TestClick("Action2");
            TestClick("Terrain_forest");
            if(p.Provinces[461].Read("terrain")!="forest")throw new Exception("Terrain");
            CaptureCheck(root,"terrain-pl");
            Travel(false);
            if(p.Provinces[461].Read("terrain")!="plains")throw new Exception("Undo terrain");
            TestClick("Back");TestClick("Action3");
            CaptureCheck(root,"shading-pl");atlas.TestShadeMask();
            TestClick("Back");TestClick("Action4");
            if(atlas.Tool!=2)throw new Exception("Object placement");
            TestClick("Back");TestClick("Action5");
            if(!fields.ContainsKey("climate"))throw new Exception("Details");
            Switch(false);Language();atlas.DoublePick(461);
            if(!mapMode||page!=AppearancePage||id!=461)throw new Exception("Double click");
            CaptureCheck(root,"appearance-en");
            Language();Switch(false);
            Console.WriteLine("OK appearance menu PL/EN, direct entry, border, zoom, terrain, clipped shading, objects, undo/redo");
        }
    }
}
#endif

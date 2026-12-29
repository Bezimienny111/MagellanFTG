using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Kettler {
    // Illustrated actions use the same keyboard and accessibility behaviour as buttons.
    sealed class ProvinceAction : Button {
        readonly string title,detail;
        readonly int icon;
        readonly bool primary;
        static readonly Font TitleFont=new Font("Segoe UI",10.25f,FontStyle.Bold);
        static readonly Font DetailFont=new Font("Segoe UI",9f);
        public ProvinceAction(int kind,string title,string detail,bool primary) {
            icon=kind;this.title=title;this.detail=detail;this.primary=primary;
            AccessibleName=title;AccessibleDescription=detail;
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;
            BackColor=primary?Color.FromArgb(8,105,98):Color.White;
            ForeColor=primary?Color.White:Color.FromArgb(25,45,56);
            FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(9,124,114):Color.FromArgb(220,239,236);
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var g=e.Graphics;
            var hint=primary?Color.FromArgb(216,248,241):Color.FromArgb(71,96,109);
            var ink=primary?Color.White:Color.FromArgb(12,108,101);
            var state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TranslateTransform(11,Height/2-17);
            using(var pen=new Pen(ink,1.8f))
            using(var fill=new SolidBrush(primary?Color.FromArgb(60,166,150):Color.FromArgb(209,235,229))) {
                pen.LineJoin=LineJoin.Round;
                pen.StartCap=pen.EndCap=LineCap.Round;
                if(icon==0||icon==1) {
                    var path=new[]{new Point(3,10),new Point(14,3),new Point(30,8),new Point(26,19),new Point(29,26),new Point(13,31),new Point(4,23)};
                    g.FillPolygon(fill,path);g.DrawPolygon(pen,path);
                    g.DrawLines(pen,new[]{new Point(14,3),new Point(18,13),new Point(12,20),new Point(13,31)});
                    foreach(var pt in new[]{new Point(18,13),new Point(12,20)}) {
                        g.FillEllipse(Brushes.White,pt.X-3,pt.Y-3,6,6);
                        g.DrawEllipse(pen,pt.X-3,pt.Y-3,6,6);
                    }
                } else if(icon==2) {
                    var mountain=new[]{new Point(2,27),new Point(14,6),new Point(20,16),new Point(25,10),new Point(33,27)};
                    g.FillPolygon(fill,mountain);g.DrawPolygon(pen,mountain);
                    g.DrawLines(pen,new[]{new Point(9,15),new Point(14,18),new Point(19,15)});
                } else if(icon==3) {
                    using(var gradient=new LinearGradientBrush(new Rectangle(4,4,26,26),Color.White,ink,35f))g.FillEllipse(gradient,4,4,26,26);
                    g.DrawEllipse(pen,4,4,26,26);
                } else if(icon==4) {
                    g.FillEllipse(fill,7,3,20,20);
                    g.DrawArc(pen,7,3,20,20,145,250);
                    g.DrawLines(pen,new[]{new Point(9,19),new Point(17,30),new Point(25,19)});
                    g.DrawEllipse(pen,13,9,8,8);
                } else if(icon==6) {
                    g.DrawLines(pen,new[]{new Point(7,28),new Point(16,5),new Point(26,28)});
                    g.DrawLine(pen,11,19,22,19);
                    g.DrawLine(pen,4,28,11,28);g.DrawLine(pen,22,28,30,28);
                } else {
                    for(int i=0;i<3;i++) {
                        int x=i==1?21:10,y=7+i*10;
                        g.DrawLine(pen,4,y,30,y);g.FillEllipse(Brushes.White,x-3,y-3,6,6);g.DrawEllipse(pen,x-3,y-3,6,6);
                    }
                }
                g.TranslateTransform(Width-33,16);
                g.DrawLines(pen,new[]{new Point(-3,-5),new Point(2,0),new Point(-3,5)});
            }
            g.Restore(state);
            var flags=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
            TextRenderer.DrawText(g,title,TitleFont,new Rectangle(55,Height/2-22,Width-83,22),ForeColor,flags);
            TextRenderer.DrawText(g,detail,DetailFont,new Rectangle(55,Height/2,Width-83,21),hint,flags);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-5,Height-5));
        }
    }

    sealed partial class Editor {
        const int AppearancePage=3,TerrainPage=4;
        static string TerrainName(string value) {
            switch(value) {
                case "plains":return L.T("Równiny","Plains");
                case "mountain":case "mountains":return L.T("Góry","Mountains");
                case "forest":return L.T("Las","Forest");
                case "desert":return L.T("Pustynia","Desert");
                case "marsh":return L.T("Bagna","Marsh");
                case "sea":case "ocean":return L.T("Morze","Sea");
                case "lake":return L.T("Jezioro","Lake");
                case "river":return L.T("Rzeka","River");
                default:return value.Replace('_',' ');
            }
        }
        void Choice(int icon,string title,string detail,Action action,bool primary=false) {
            var c=new ProvinceAction(icon,title,detail,primary){Name="Action"+icon};
            c.Click+=(s,e)=>Guard(action);
            Add(form,c,15,row,321,58);row+=65;
        }
        void OpenAppearance() {
            if(p==null)return;
            if(!mapMode) {
                Apply();
                SetMode(true);
                Populate();
            } else if(page!=AppearancePage)ChangeView(AppearancePage,0);
            atlas.Focus();
        }
        Point lastCentre;
        int framedID;
        double lastZoom;
        void RestoreView() {
            if(framedID==id && lastZoom>0){atlas.Zoom=lastZoom;atlas.Go(lastCentre);}
            lastZoom=0;
        }
        void BeginEdit(int nextPage,int nextTool) {
            ChangeView(nextPage,nextTool);
            if(nextPage!=0) {
                lastCentre=atlas.ViewCentre;lastZoom=atlas.Zoom;framedID=id;
                atlas.FrameSelected();
            }
            atlas.Focus();
        }
        void AppearanceMenu(Node n) {
            Section(L.T("WYGLĄD PROWINCJI","PROVINCE APPEARANCE"));
            Choice(1,L.T("Zmień kształt i granice","Edit shape and borders"),
                L.T("Przeciągnij granicę lub dorysuj obszar","Drag a border or draw an area"),()=>BeginEdit(1,8));
            Choice(2,L.T("Zmień rodzaj terenu","Change terrain"),
                L.T("Obecnie  ·  ","Current  ·  ")+TerrainName(n.Read("terrain")),()=>BeginEdit(TerrainPage,0));
            Choice(6,L.T("Napis na mapie","Map lettering"),
                L.T("Ułóż nazwę na łuku lub odtwórz tło","Curve a name or restore the background"),EditLettering);
            Choice(3,L.T("Maluj cieniowanie","Paint shading"),
                L.T("Rozjaśnij lub przyciemnij grafikę","Lighten or darken the artwork"),()=>BeginEdit(1,7));
            Choice(4,L.T("Rozmieść obiekty","Place objects"),
                L.T("Miasto, port, armia i manufaktura","City, port, army and manufactory"),()=>BeginEdit(2,2));
            Choice(5,L.T("Pozostałe dane prowincji","Other province details"),
                L.T("Nazwa, region, klimat i gospodarka","Name, region, climate and economy"),()=>ChangeView(0,0));
            Note(L.T("Kliknij inną prowincję na mapie, aby zmienić wybór. Zmiany mapy dotyczą wszystkich scenariuszy w kopii moda.",
                     "Click another province to select it. Map edits apply to all scenarios in the mod copy."));
        }
        void TerrainPicker(Node n) {
            Section(L.T("RODZAJ TERENU","TERRAIN TYPE"));
            string current=n.Read("terrain");
            var types=new[]{"plains","forest","mountain","mountains","marsh","desert"};
            var options=p.Provinces.Values.Select(x=>x.Read("terrain")).Distinct().ToList();
            if(!types.Contains(current)) {
                Note(L.T("To nie jest prowincja lądowa. Wybierz obszar lądu na mapie. Zaawansowane ustawienia znajdziesz w danych prowincji.",
                         "Select a land province on the map. Advanced settings are in province details."));
                var details=ActionButton(L.T("Dane prowincji","Province details"),313,()=>ChangeView(0,0));
                Add(form,details,16,row,313,36);row+=45;return;
            }
            Note(L.T("Kliknij rodzaj terenu, aby go zmienić. Zmienia to także warunki w grze. Cofnij przywraca poprzedni wybór.",
                     "Click a terrain type to apply it. This also affects gameplay. Undo restores the previous type."));
            foreach(string item in types.Where(options.Contains)) {
                string key=item;
                bool selected=key==current;
                var b=ActionButton(TerrainName(key)+(selected?"     ✓":""),312,()=>{
                    if(selected)return;
                    p.MapFields(id,new Dictionary<string,string>{{"terrain",key}});
                    RefreshData();
                });
                b.Name="Terrain_"+key;
                b.TextAlign=ContentAlignment.MiddleLeft;b.Padding=new Padding(43,0,0,0);
                b.ForeColor=selected?Sea:Navy;
                b.BackColor=selected?Color.FromArgb(216,239,235):Color.White;
                b.FlatAppearance.MouseOverBackColor=Color.FromArgb(226,240,238);
                b.Paint+=(s,e)=>{
                    using(var swatch=new SolidBrush(Color.FromArgb(Atlas.TerrainColor(key)|unchecked((int)0xff000000))))
                        e.Graphics.FillRectangle(swatch,12,8,23,23);
                };
                Add(form,b,16,row,312,39);row+=45;
            }
            Note(L.T("Kolory na podglądzie oznaczają rodzaje terenu. Kolor polityczny zależy od właściciela.",
                     "Preview colours represent terrain types. Political colours depend on ownership."));
        }
        void ShadingControls() {
            Section(L.T("MALOWANIE CIENIOWANIA","PAINT SHADING"));
            Note(L.T("Przeciągnij po zaznaczonej prowincji. Każde pociągnięcie zmienia jasność i można je cofnąć.",
                     "Drag over the selected province. Each stroke changes brightness and can be undone."));
            var modes=new[]{L.T("Rozjaśniaj","Lighten"),L.T("Przyciemniaj","Darken"),L.T("Stały ton","Set tone")};
            for(int i=0;i<modes.Length;i++) {
                int mode=i;
                var b=ActionButton(modes[i],100,()=>{atlas.ShadeMode=mode;Populate();atlas.Focus();});
                b.Name="ShadeMode"+mode;
                if(atlas.ShadeMode==mode)b.BackColor=Sea;
                Add(form,b,16+i*106,row,103,34);
            }
            row+=46;
            SizeInput(false);
            bool absolute=atlas.ShadeMode==2;
            var amount=new NumericUpDown{Minimum=absolute?0:1,Maximum=absolute?63:24,Value=absolute?atlas.ShadeValue:atlas.ShadeStrength};
            amount.ValueChanged+=(s,e)=>{if(absolute)atlas.ShadeValue=(int)amount.Value;else atlas.ShadeStrength=(int)amount.Value;};
            Add(form,LabelOf(absolute?L.T("Jasność  0–63","Brightness  0–63"):L.T("Siła pędzla","Strength"),152),16,row,156,28);
            Add(form,amount,187,row,141,27);row+=36;
            var mask=Toggle(L.T("Tylko wybrana prowincja","Selected province only"),atlas.ClipShade,v=>{atlas.ClipShade=v;atlas.Invalidate();});
            mask.ForeColor=Navy;Add(form,mask,16,row,316,28);row+=33;
            var square=Toggle(L.T("Kwadratowy pędzel","Square brush"),atlas.Square,v=>{atlas.Square=v;atlas.Invalidate();});
            square.ForeColor=Navy;Add(form,square,16,row,313,28);row+=36;
            Note(L.T("Ctrl + klik wybiera inną prowincję. Napisy i obrysy na oryginalnej grafice też można zamalować.",
                     "Ctrl + click selects a different province. This brush can also paint over original lettering and outlines."));
        }
    }
}

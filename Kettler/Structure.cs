using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Kettler {
    sealed partial class Editor {
        static TreeNode Branch(Node n) {
            var title=n.Key;
            if(n.Key=="country")title+="   "+n.Read("tag");
            if(n.Get("name")!=null)title+="   "+n.Read("name");
            if(n.Get("location")!=null)title+="   #"+n.Read("location");
            if(n.Key=="relation")title+="   "+n.Read("tag");
            if(n.Key=="province")title+="   #"+n.Read("id");
            if(n==n.Doc.Root)title=n.Doc.Name;
            TreeNode node=new TreeNode(title){Tag=n};
            if(n.Items.Any(v=>v.Items!=null))node.Nodes.Add("…");
            return node;
        }
        // A lazy tree also exposes mod-specific sub-blocks without a fixed schema.
        void Structure() {
            if(p==null)return;
            Apply();
            using(var d=Dialog(L.T("Struktura scenariusza • kraje, wojska, dyplomacja, daty","Scenario structure • countries, units, diplomacy, dates"),1010,690)) {
                var tree=new TreeView{Dock=DockStyle.Left,Width=366,HideSelection=false,ItemHeight=24};
                var grid=new DataGridView{Dock=DockStyle.Fill,BackgroundColor=Paper,RowHeadersWidth=34,AllowUserToOrderColumns=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
                grid.Columns.Add("key",L.T("Pole","Field"));grid.Columns.Add("value",L.T("Wartość","Value"));
                grid.Columns[0].ReadOnly=true;
                var bottom=new FlowLayoutPanel{Height=57,Dock=DockStyle.Bottom,Padding=new Padding(8,7,0,0),BackColor=Navy};
                var top=LabelOf("",600);top.Dock=DockStyle.Top;top.Height=44;
                top.Padding=new Padding(12,0,0,0);top.AutoEllipsis=true;
                Node current=null;
                bool pending=false,populating=false;
                Action<Node> show=n=>{
                    populating=true;current=n;grid.Rows.Clear();
                    grid.AllowUserToAddRows=n!=null;grid.AllowUserToDeleteRows=n!=null;
                    grid.Columns[0].ReadOnly=false;
                    top.Text=n==null?L.T("Wybierz blok po lewej. Podwójne kliknięcie rozwija listę.","Choose a block on the left. Double-click to expand it."):n.Doc.Name+"    /    "+n.Key;
                    if(n!=null)foreach(var entry in n.Items.Where(v=>v.Items==null)) {
                        var r=grid.Rows[grid.Rows.Add(entry.Key,entry.Value)];
                        r.Tag=entry;r.Cells[0].ReadOnly=true;
                        if(entry.Key=="include")r.ReadOnly=true;
                    }
                    pending=populating=false;
                };
                grid.CellValueChanged+=(s,e)=>{if(!populating)pending=true;};
                grid.UserDeletedRow+=(s,e)=>pending=true;
                tree.BeforeExpand+=(s,e)=>{
                    Node n=e.Node.Tag as Node;
                    if(n==null||e.Node.Nodes.Count==0||e.Node.Nodes[0].Tag!=null)return;
                    e.Node.Nodes.Clear();
                    foreach(var child in n.Items.Where(x=>x.Items!=null))e.Node.Nodes.Add(Branch(child));
                };
                tree.BeforeSelect+=(s,e)=>{
                    grid.EndEdit();
                    if(pending&&!Confirm(L.T("Porzucić zmiany bieżącego bloku?","Discard changes to this block?")))e.Cancel=true;
                };
                tree.AfterSelect+=(s,e)=>show(e.Node.Tag as Node);
                var countries=tree.Nodes.Add(L.T("Państwa   /   ","Countries   /   ")+p.Countries.Count);
                TreeNode selected=null;
                foreach(var c in p.Countries) {
                    var v=Branch(c.Value);countries.Nodes.Add(v);
                    if(c.Key==p.At(id).Owner)selected=v;
                }
                var blocks=tree.Nodes.Add(L.T("Scenariusz i stosunki międzynarodowe","Scenario and diplomacy"));
                foreach(var doc in p.Docs.Values.Where(x=>x.Name!=Project.Database))
                    foreach(var n in doc.Root.Items.Where(x=>x.Items!=null&&x.Key!="country"&&x.Key!="province"))blocks.Nodes.Add(Branch(n));
                var files=tree.Nodes.Add(L.T("Wszystkie dokumenty","All documents"));
                foreach(var doc in p.Docs.Values.OrderBy(x=>x.Name))files.Nodes.Add(Branch(doc.Root));
                Action<Edits> commit=edits=>{
                    var result=edits.Result();
                    if(result.Count>0)p.ReplaceText(current.Doc,result.Values.Single().Text);
                    pending=false;RefreshData();d.Close();
                };
                bottom.Controls.Add(ActionButton(L.T("Zastosuj pola","Apply fields"),147,()=>{
                    if(current==null)return;
                    grid.EndEdit();
                    var edits=new Edits();
                    var removed=current.Items.Where(n=>n.Items==null).ToList();
                    foreach(DataGridViewRow row in grid.Rows) {
                        if(row.IsNewRow)continue;
                        var old=row.Tag as Node;
                        string key=Convert.ToString(row.Cells[0].Value).Trim();
                        string value=Convert.ToString(row.Cells[1].Value).Trim();
                        if(old!=null) {
                            removed.Remove(old);
                            if(value==old.Value)continue;
                        }
                        if(value==""||key=="include"||!Regex.IsMatch(key,@"^\w*$"))throw new InvalidDataException(L.T("Sprawdź pole ","Check field ")+key);
                        bool quote=old!=null?old.Doc.Text[old.At]=='"':key=="name"||value.Contains(" ");
                        string text=(key==""?"":key+" = ")+Project.Safe(value,quote);
                        if(old==null)edits.Add(current,text);else edits.Replace(old,text);
                    }
                    foreach(var n in removed)edits.Replace(n,"");
                    commit(edits);
                }));
                bottom.Controls.Add(ActionButton(L.T("+ Blok","+ Block"),100,()=>{
                    if(current==null||pending)throw new InvalidDataException(L.T("Najpierw wybierz blok i zastosuj zmiany pól.","Select a block and apply your field changes first."));
                    using(var add=Dialog(L.T("Nowy blok","New block"),600,320)) {
                        var box=new TextBox{Multiline=true,AcceptsTab=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Text="relation = { tag = BYZ value = 0 }"};
                        var apply=ActionButton(L.T("Dodaj do ","Add to ")+current.Key,230,()=>{
                            var doc=current.Doc.With(box.Text);
                            if(doc.Root.Items.Count!=1||doc.Root.Items[0].Items==null)throw new InvalidDataException(L.T("Wpisz pojedynczy blok.","Enter a single block."));
                            var edits=new Edits();edits.Add(current,box.Text);add.Close();commit(edits);
                        });
                        apply.Dock=DockStyle.Bottom;add.Controls.Add(box);add.Controls.Add(apply);add.ShowDialog(d);
                    }
                }));
                bottom.Controls.Add(ActionButton(L.T("Usuń blok","Delete block"),115,()=>{
                    if(current==null||current==current.Doc.Root||pending)return;
                    if(!Confirm(L.T("Usunąć blok ","Delete block ")+current.Key+L.T(" wraz z zawartością?"," and its contents?")))return;
                    var edits=new Edits();edits.Replace(current,"");commit(edits);
                }));
                var help=LabelOf(L.T("Nowy wiersz dodaje pole. Delete usuwa zaznaczony wiersz.","Add a row to insert a field. Press Delete to remove a row."),490);
                help.ForeColor=Color.White;bottom.Controls.Add(help);
                d.FormClosing+=(s,e)=>{grid.EndEdit();if(pending&&!Confirm(L.T("Porzucić zmiany pól?","Discard field changes?")))e.Cancel=true;};
                d.Controls.Add(grid);d.Controls.Add(top);d.Controls.Add(tree);d.Controls.Add(bottom);
                tree.SelectedNode=selected??blocks;
                if(selected!=null)selected.Expand();
                d.ShowDialog(this);
            }
        }
    }
}

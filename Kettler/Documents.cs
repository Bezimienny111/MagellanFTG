using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;

namespace Kettler {
    // Character spans point into the immutable source. Never serialize the syntax tree.
    sealed class Node {
        public Document Doc;
        public string Key, Value;
        public int Start, At, End;
        public List<Node> Items;
        public string Raw { get { return Doc.Text.Substring(Start,End-Start); } }
        public IEnumerable<Node> All(string key) {
            return Items == null ? Enumerable.Empty<Node>() : Items.Where(n=>n.Key==key);
        }
        public Node Get(string key) { return All(key).LastOrDefault(); }
        public string Read(string key) { var n=Get(key); return n==null ? "" : n.Value; }
        public int Number(string key) { int i; return int.TryParse(Read(key),out i)?i:-1; }
        public string PathValue(string path) {
            Node n=this;
            foreach(string k in path.Split('.')) { n=n.Get(k); if(n==null)return ""; }
            return n.Value;
        }
    }

    sealed class Document {
        public readonly string Name, Text;
        public readonly Encoding Codec;
        public readonly Node Root;
        public string NL { get { return Text.Contains("\r\n")?"\r\n":"\n"; } }
        int pos;
        public static Document Load(string name,string path) {
            byte[] b=File.ReadAllBytes(path);
            bool bom=b.Length>=3 && b[0]==239 && b[1]==187 && b[2]==191;
            Encoding enc=Encoding.GetEncoding(1252,EncoderFallback.ExceptionFallback,DecoderFallback.ExceptionFallback);
            if(bom)enc=new UTF8Encoding(true,true);
            else if(b.Any(v=>v>=128)) {
                var utf=new UTF8Encoding(false,true);
                try { utf.GetCharCount(b); enc=utf; } catch(DecoderFallbackException) {}
            }
            return new Document(name,enc.GetString(b,bom?3:0,b.Length-(bom?3:0)),enc);
        }
        public Document(string name,string text,Encoding enc) {
            Name=name; Text=text; Codec=enc;
            Root=new Node { Doc=this, Key="", Value="", Items=new List<Node>(), End=Text.Length+1 };
            Parse(Root,0);
        }
        public Document With(string s) { Codec.GetByteCount(s); return new Document(Name,s,Codec); }
        public byte[] Bytes() { return Codec.GetPreamble().Concat(Codec.GetBytes(Text)).ToArray(); }
        void Fail(string why) { throw new InvalidDataException(Name+" ("+(1+Text.Take(pos).Count(c=>c=='\n'))+"): "+why); }
        char Peek() {
            while(pos<Text.Length) {
                if(char.IsWhiteSpace(Text[pos]))pos++;
                else if(Text[pos]=='#') { while(pos<Text.Length && Text[pos]!='\n')pos++; }
                else return Text[pos];
            }
            return '\0';
        }
        string Token() {
            int a=pos;
            if(Text[pos]=='"') {
                pos++;
                while(pos<Text.Length && Text[pos]!='"')pos++;
                if(pos==Text.Length)Fail(L.T("Brak cudzysłowu końcowego","Missing closing quote"));
                return Text.Substring(a+1,pos++-a-1);
            }
            while(pos<Text.Length && !char.IsWhiteSpace(Text[pos]) && "{}=#\"".IndexOf(Text[pos])<0)pos++;
            if(a==pos)Fail(L.T("Nieoczekiwany znak","Unexpected character"));
            return Text.Substring(a,pos-a);
        }
        void Parse(Node parent,int depth) {
            if(depth>128)Fail(L.T("Zbyt głębokie zagnieżdżenie","Nesting too deep"));
            for(;;) {
                char c=Peek();
                if(c=='\0') { if(depth>0)Fail(L.T("Brakuje }","Missing }")); return; }
                if(c=='}') { if(depth==0)Fail(L.T("Nadmiarowe }","Unexpected }")); pos++; return; }
                var n=new Node { Doc=this, Key="", Value="", Start=pos, At=pos };
                if(c!='{') {
                    string token=Token(); int end=pos;
                    if(Peek()!='=') { n.Value=token; n.End=end; parent.Items.Add(n); continue; }
                    n.Key=token.ToLowerInvariant(); pos++; c=Peek(); n.At=pos;
                    if(c=='}'||c=='\0')Fail(L.T("Brak wartości ","Missing value for ")+token);
                }
                if(c=='{') { pos++; n.Items=new List<Node>(); Parse(n,depth+1); }
                else n.Value=Token();
                n.End=pos; parent.Items.Add(n);
            }
        }
    }

    sealed class Edits {
        sealed class Part { public int Start,End; public string Text; }
        readonly Dictionary<Document,List<Part>> changes=new Dictionary<Document,List<Part>>();
        readonly Dictionary<Node,Dictionary<string,Dictionary<string,string>>> pending=new Dictionary<Node,Dictionary<string,Dictionary<string,string>>>();
        void Change(Document d,int a,int b,string text) {
            if(!changes.ContainsKey(d))changes[d]=new List<Part>();
            changes[d].Add(new Part { Start=a,End=b,Text=text });
        }
        public void Replace(Node n,string text) { Change(n.Doc,n.Start,n.End,text); }
        public void Add(Node parent,string text) {
            string nl=parent.Doc.NL;
            Change(parent.Doc,parent.End-1,parent.End-1,nl+(parent==parent.Doc.Root?"":"\t")+text+nl);
        }
        public void Set(Node parent,string path,string value) {
            int dot=path.IndexOf('.');
            string key=dot<0?path:path.Substring(0,dot);
            Node n=parent.Get(key);
            if(dot>=0) {
                if(n!=null && n.Items==null)throw new InvalidDataException(key+L.T(" wymaga bloku"," requires a block"));
                if(n!=null)Set(n,path.Substring(dot+1),value);
                else if(value!="") {
                    if(!pending.ContainsKey(parent))pending[parent]=new Dictionary<string,Dictionary<string,string>>();
                    if(!pending[parent].ContainsKey(key))pending[parent][key]=new Dictionary<string,string>();
                    pending[parent][key][path.Substring(dot+1)]=value;
                }
            } else if(n==null) { if(value!="")Add(parent,key+" = "+value); }
            else if(value=="")Replace(n,"");
            else Change(n.Doc,n.At,n.End,value);
        }
        static string Nested(Dictionary<string,string> values) {
            var parts=new List<string>();
            foreach(var group in values.GroupBy(p=>p.Key.Split('.')[0])) {
                if(values.ContainsKey(group.Key))parts.Add(group.Key+" = "+values[group.Key]);
                else parts.Add(group.Key+" = { "+Nested(group.ToDictionary(p=>p.Key.Substring(group.Key.Length+1),p=>p.Value))+" }");
            }
            return string.Join(" ",parts);
        }
        public void Member(Node parent,string key,int id,bool present) {
            var lists=parent.All(key).ToArray();
            var matches=lists.SelectMany(l=>l.Items).Where(n=>n.Value==id.ToString()).ToArray();
            if(!present) { foreach(var m in matches)Replace(m,""); }
            else if(matches.Length==0) {
                if(lists.Length==0)Add(parent,key+" = { "+id+" }");
                else { var l=lists.Last(); Change(l.Doc,l.End-1,l.End-1," "+id+" "); }
            }
        }
        public Dictionary<string,Document> Result() {
            foreach(var parent in pending)foreach(var entry in parent.Value)
                Add(parent.Key,entry.Key+" = { "+Nested(entry.Value)+" }");
            pending.Clear();
            var result=new Dictionary<string,Document>();
            foreach(var pair in changes) {
                var b=new StringBuilder(pair.Key.Text);
                int ceiling=b.Length;
                foreach(var e in pair.Value.OrderByDescending(x=>x.Start).ThenByDescending(x=>x.End)) {
                    if(e.End>ceiling)throw new InvalidOperationException(L.T("Nakładające się zmiany","Overlapping changes"));
                    b.Remove(e.Start,e.End-e.Start).Insert(e.Start,e.Text);
                    ceiling=e.Start;
                }
                var s=b.ToString();
                if(s!=pair.Key.Text)result.Add(pair.Key.Name,pair.Key.With(s));
            }
            return result;
        }
    }
}

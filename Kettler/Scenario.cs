using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace Kettler {
    sealed partial class Project {
        public static readonly string[] CityKeys={"name","population","fortress.level","capital","bailiff","courthouse","cityrights","shipyard","barrack","manufactory"};
        public static readonly string[] ProvinceKeys={"culture","religion","goods","income","manpower"};
        public Dictionary<string,string> ScenarioFields(int id) {
            var s=At(id);
            var fields=new Dictionary<string,string> {
                {"owner",s.Owner},{"control",s.Control},{"national",string.Join(" ",s.National)},{"claims",string.Join(" ",s.Claims)}
            };
            foreach(string k in CityKeys)fields[k]=s.City==null?"":s.City.PathValue(k);
            foreach(string k in ProvinceKeys)fields[k]=s.Value(Provinces[id],k);
            return fields;
        }
        HashSet<string> Tags(string text) {
            var tags=new HashSet<string>(text.ToUpperInvariant().Split(new[]{' ',',',';','\t'},StringSplitOptions.RemoveEmptyEntries));
            foreach(string t in tags)if(!Countries.ContainsKey(t))throw new InvalidDataException(L.T("Nieznany tag kraju: ","Unknown country tag: ")+t);
            return tags;
        }
        void Membership(Edits changes,int id,string field,IEnumerable<string> before,string value) {
            var next=Tags(value);
            foreach(string t in before.Where(t=>t!="").Distinct().Except(next))changes.Member(Countries[t],field,id,false);
            foreach(string t in next.Except(before))changes.Member(Countries[t],field,id,true);
        }
        public void UpdateScenario(int id,Dictionary<string,string> fields) {
            var s=At(id); var before=ScenarioFields(id);
            var changes=new Edits();
            string owner=fields["owner"].ToUpperInvariant(), control=fields["control"].ToUpperInvariant();
            if(owner!=""&&!Countries.ContainsKey(owner)||control!=""&&!Countries.ContainsKey(control))throw new InvalidDataException(L.T("Wybierz kraj z listy","Select a country from the list"));
            bool transfer=owner!=s.Owner;
            if((transfer||CityKeys.Any(k=>fields[k]!=before[k])) && new[]{"river","sea","ocean","lake","terra_incognita"}.Contains(Provinces[id].Read("terrain")))
                throw new InvalidDataException(L.T("Wybierz prowincję lądową dla właściciela lub miasta.","Choose a land province to assign ownership or a city."));
            foreach(var k in new[]{"capital","bailiff","courthouse","cityrights","shipyard","barrack"})
                if(fields[k]!=before[k] && fields[k]!="" && fields[k]!="yes" && fields[k]!="no")
                    throw new InvalidDataException(k+L.T(" wymaga yes lub no."," requires yes or no."));
            if(transfer && s.Owner!="" && owner=="")throw new InvalidDataException(L.T("Wskaż nowego właściciela","Select a new owner"));
            if(transfer && s.City!=null && s.City.Read("capital")=="yes")throw new InvalidDataException(L.T("Najpierw wyznacz nową stolicę dotychczasowego właściciela.","First assign a new capital to the current owner."));
            if(transfer && s.City!=null && s.CityTag!=s.Owner)throw new InvalidDataException(L.T("Miasto i właściciel są przypisani do różnych państw.","City and province have different owners."));
            Membership(changes,id,"ownedprovinces",new[]{s.Owner},owner);
            Membership(changes,id,"controlledprovinces",new[]{s.Control},control);
            Membership(changes,id,"nationalprovinces",s.National,fields["national"]);
            Membership(changes,id,"claimedprovinces",s.Claims,fields["claims"]);
            if(transfer && owner!="")changes.Member(Countries[owner],"knownprovinces",id,true);
            if(transfer || CityKeys.Any(k=>fields[k]!=before[k])) {
                if(owner=="")throw new InvalidDataException(L.T("Miasto wymaga właściciela.","A city requires an owner."));
                string raw=s.City==null?"city = { location = "+id+" population = 1000 }":s.City.Raw;
                Document doc=new Document("city",raw,Countries[owner].Doc.Codec);
                Node city=doc.Root.Items.Single();
                var edit=new Edits();
                foreach(string k in CityKeys) {
                    string val=fields[k];
                    if(val==before[k])continue;
                    if(k=="population" && (val==""||int.Parse(val)<0))throw new InvalidDataException(L.T("Wpisz nieujemną liczbę ludności.","Enter a non-negative population."));
                    if(k=="fortress.level" && (val==""||val=="0")) { edit.Set(city,"fortress",""); continue; }
                    if(k=="fortress.level" && (int.Parse(val)<1||int.Parse(val)>6))throw new InvalidDataException(L.T("Fort wymaga poziomu 0–6.","Fort level must be between 0 and 6."));
                    if(k=="capital") {
                        if(val!="yes" && before[k]=="yes")throw new InvalidDataException(L.T("Wybierz nowe miasto stołeczne i tam ustaw stolicę.","Select a new city and make it the capital."));
                        if(val=="yes")foreach(var other in Countries[owner].All("city").Where(n=>n.Read("capital")=="yes" && n!=s.City))changes.Set(other,"capital","");
                    }
                    edit.Set(city,k,Safe(val,k=="name"));
                }
                var result=edit.Result();
                if(result.Count>0)raw=result["city"].Text;
                if(s.City!=null)changes.Replace(s.City,transfer?"":raw);
                if(transfer||s.City==null)changes.Add(Countries[owner],raw);
            }
            var extra=new List<string>();
            foreach(string k in ProvinceKeys) {
                if(before[k]==fields[k])continue;
                string val=Safe(fields[k],false);
                if(val!=""&&(k=="income"||k=="manpower"))int.Parse(val);
                if(val==""||val==Provinces[id].Read(k)) {
                    foreach(var node in s.Overrides)foreach(var entry in node.All(k))changes.Replace(entry,"");
                } else if(s.Overrides.Count>0)changes.Set(s.Source(k)??s.Overrides.Last(),k,val);
                else extra.Add(k+" = "+val);
            }
            if(extra.Count>0)changes.Add(Docs[Scenario].Root,"province = { id = "+id+" "+string.Join(" ",extra)+" }");
            Commit("Scenariusz • "+id+" "+Name(id),changes);
        }
        public void ReplaceText(Document doc,string text) {
            var parsed=doc.With(text);
            if(parsed.Root.Items.Any(n=>n.Key==""))throw new InvalidDataException(L.T("Wpis poza blokiem dokumentu.","Entry outside a document block."));
            if(doc.Name==Database && (!parsed.Root.All("province").Select(n=>n.Number("id")).OrderBy(i=>i)
                    .SequenceEqual(doc.Root.All("province").Select(n=>n.Number("id")).OrderBy(i=>i)) ||
                    (reserved!=null && !parsed.Root.All("province").Any(n=>n.Raw==reserved.Raw))))
                throw new InvalidDataException(L.T("Użyj narzędzia + Prowincja do zmiany listy ID.","Use + Province to change the ID list."));
            if(!parsed.Root.All("include").Select(n=>n.Value).SequenceEqual(doc.Root.All("include").Select(n=>n.Value)))
                throw new InvalidDataException(L.T("Nie zmieniaj listy include w otwartym projekcie.","Keep the include list unchanged in an open project."));
            var changes=new Edits();
            var all=new Node { Doc=doc,Start=0,End=doc.Text.Length };
            changes.Replace(all,text);
            Commit("Źródło • "+doc.Name,changes);
        }
    }
}

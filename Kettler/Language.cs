using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace Kettler {
    static class L {
        static readonly string PathName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Kettler.lang");
        public static bool English;
        static L() {
            try {English=File.Exists(PathName)&&File.ReadAllText(PathName).Trim()=="en";}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        public static void Save() {
            try {File.WriteAllText(PathName,English?"en":"pl");}
            catch(Exception e) {
                MessageBox.Show(T("Nie udało się zapamiętać języka.\r\n","Could not save your language preference.\r\n")+e.Message,"Kettler");
            }
        }
        public static string T(string pl,string en){return English?en:pl;}
        public static string Position(int index){return Word(new[]{"Miasto","Armia","Port","Manufaktura","Środek"}[index]);}
        public static string Word(string key) {
            string value;
            return English&&words.TryGetValue(key,out value)?value:key;
        }
        // History keeps its original identifiers so a language change works mid-session.
        public static string History(string text) {
            if(English)foreach(var pair in words)
                if((pair.Key.EndsWith(" ")||text.StartsWith(pair.Key+" • ",StringComparison.Ordinal))&&text.StartsWith(pair.Key,StringComparison.Ordinal))
                    return pair.Value+text.Substring(pair.Key.Length);
            return text;
        }
        static readonly Dictionary<string,string> words=new Dictionary<string,string> {
            {"Scenariusz","Scenario"},
            {"Mapa","Map"},
            {"Zapisz kopię","Save copy"},
            {"Otwórz","Open"},
            {"Cofnij","Undo"},
            {"Ponów","Redo"},
            {"Zmiany","Changes"},
            {"Znajdź","Find"},
            {"Całość","Fit"},
            {"Nazwy","Labels"},
            {"Granice","Borders"},
            {"Minimapa","Minimap"},
            {"Kraje","Countries"},
            {"Struktura","Structure"},
            {"+ Prowincja","+ Province"},
            {"Zastosuj zmiany    Ctrl + Enter","Apply changes    Ctrl + Enter"},
            {"Właściciele","Ownership"},
            {"Kontrola","Control"},
            {"Kultury","Cultures"},
            {"Religie","Religions"},
            {"Teren","Terrain"},
            {"Numery ID","Province IDs"},
            {"Towary","Goods"},
            {"Cieniowanie","Shading"},
            {"Dane","Details"},
            {"Pozycje","Positions"},
            {"Prowincja","Province"},
            {"Miasto","City"},
            {"Źródła","Sources"},
            {"Przesuń granicę","Move border"},
            {"Pędzel ID","ID brush"},
            {"Linia","Line"},
            {"Wielokąt","Polygon"},
            {"Cień","Shade"},
            {"Armia","Army"},
            {"Manufaktura","Manufactory"},
            {"Środek","Centre"},
            {"DEFINICJA PROWINCJI","PROVINCE DETAILS"},
            {"Nazwa / klucz","Name / key"},
            {"Nazwa miasta","City name"},
            {"Typ","Type"},
            {"ID morza","Sea zone ID"},
            {"Klimat","Climate"},
            {"Kontynent","Continent"},
            {"Obszar","Area"},
            {"Kultura","Culture"},
            {"Religia","Religion"},
            {"Towar","Goods"},
            {"Dochód","Income"},
            {"Rekruci","Manpower"},
            {"Wartość kopalni","Mine value"},
            {"Modyfikator CoT","CoT modifier"},
            {"Kolonizacja","Colonisation"},
            {"PAŃSTWA","COUNTRIES"},
            {"Właściciel","Owner"},
            {"Narodowa","Core of"},
            {"Roszczenia","Claims"},
            {"NADPISANIA SCENARIUSZA","SCENARIO OVERRIDES"},
            {"FAKTORIA","TRADING POST"},
            {"MIASTO","CITY"},
            {"Nazwa","Name"},
            {"Ludność","Population"},
            {"Poziom fortu","Fort level"},
            {"Stolica","Capital"},
            {"Poborca","Tax collector"},
            {"Sąd","Courthouse"},
            {"Prawa miejskie","City rights"},
            {"Stocznia","Shipyard"},
            {"Koszary","Barracks"},
            {"ŹRÓDŁA I JEDNOSTKI","SOURCES AND UNITS"},
            {"Skarbiec","Treasury"},
            {"Inflacja","Inflation"},
            {"Kupcy","Merchants"},
            {"Koloniści","Colonists"},
            {"Plik AI","AI file"},
            {"Mocarstwo","Major power"},
            {"Państwo kolonialne","Colonial nation"},
            {"Przesunięcie granicy","Move border"},
            {"Dwa miasta w ","Two cities in "},
            {"Podwójna własność ","Duplicate owner "},
            {"Podwójna kontrola ","Duplicate control "},
            {"Nieznane ID ","Unknown ID "},
            {"Miasto poza granicami kraju: ","City outside country borders: "},
            {"Granice • ID ","Borders • ID "},
            {"Cieniowanie • ","Shading • "},
            {"Napis • ","Map lettering • "},
            {"Mapa • ","Map • "},
            {"Nowa prowincja • ","New province • "},
            {"Scenariusz • ","Scenario • "},
            {"Źródło • ","Source • "},
            {"Państwo • ","Country • "},
        };
    }
}

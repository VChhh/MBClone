using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace Briarwatch
{
    // Translates the interface when it is shown, so the game code only contains English.
    // Resources/Languages/<code>.txt holds lines of "English = translation". Numbers are written # and
    // names from the [names] section @. "#2" or "@2" picks one by position when the order changes.
    public static class Words
    {
        public static readonly (string code,string name)[] Languages={("en","English"),("zh","中文")};
        static Dictionary<string,string> table,names;
        static readonly Dictionary<string,string> shown=new();
        static Regex known;
        // Phrases without a translation, for whoever maintains the language files.
        public static readonly HashSet<string> Missing=new();
        public static bool On=>table!=null;

        public static void Choose(int language)
        {
            shown.Clear();Missing.Clear();table=names=null;known=null;
            if(language<=0 || language>=Languages.Length) return;
            var file=Resources.Load<TextAsset>("Languages/"+Languages[language].code);
            if(!file) return;
            table=new();names=new();
            bool naming=false;
            foreach(string raw in file.text.Split('\n'))
            {
                string line=raw.Trim();
                if(line.Length==0 || line.StartsWith("//")) continue;
                if(line[0]=='['){naming=line=="[names]";continue;}
                int at=line.IndexOf(" = ",StringComparison.Ordinal);
                if(at>0) (naming?names:table)[line.Substring(0,at)]=line.Substring(at+3);
                // Headings show some names in capitals.
                if(at>0 && naming) names[line.Substring(0,at).ToUpperInvariant()]=line.Substring(at+3);
            }
            var all=new List<string>(names.Keys);
            all.Sort((a,b)=>b.Length-a.Length);
            known=new Regex(@"\b("+string.Join("|",all.ConvertAll(Regex.Escape))+@")\b|\[[^\]]+\]");
        }

        static readonly Regex gaps=new(@"(\s{2,}/\s{2,}|\s{2,}|\n)"), digits=new(@"\d+(?:[.,]\d+)*"), slots=new(@"([#@])(\d?)"), ends=new(@"(?<=[.!?]) "), keyName=new(@"^[A-Z0-9]{1,3}$");

        public static string Say(string text)
        {
            if(table==null || string.IsNullOrWhiteSpace(text)) return text;
            if(shown.TryGetValue(text,out string done)) return done;
            if(shown.Count>4000) shown.Clear();
            var parts=gaps.Split(text);
            for(int i=0;i<parts.Length;i+=2) parts[i]=Phrase(parts[i]);
            return shown[text]=string.Concat(parts);
        }

        static string Phrase(string text)
        {
            if(text.Length==0) return text;
            string whole=Find(text);
            if(whole!=null) return whole;
            // Messages are often several known sentences in a row.
            var sentences=ends.Split(text);
            if(sentences.Length>1)
            {
                var said=Array.ConvertAll(sentences,Find);
                if(!Array.Exists(said,s=>s==null)) return string.Concat(said);
                foreach(string s in sentences) if(Find(s)==null) Missing.Add(Key(s,null,null));
                return text;
            }
            // Lists of loot are joined with commas.
            var items=text.Split(", ");
            if(items.Length>1)
            {
                var said=Array.ConvertAll(items,Find);
                if(!Array.Exists(said,s=>s==null)) return string.Join("，",said);
            }
            Missing.Add(Key(text,null,null));
            return text;
        }

        static string Key(string text,List<string> numbers,List<string> people)
        {
            text=known.Replace(text,m=>{people?.Add(m.Value[0]=='['?"["+Say(m.Value.Substring(1,m.Length-2))+"]":names[m.Value]);return "@";});
            return digits.Replace(text,m=>{numbers?.Add(m.Value);return "#";});
        }

        static string Find(string text)
        {
            if(table.TryGetValue(text,out string exact)) return exact;
            if(keyName.IsMatch(text)) return text;
            var numbers=new List<string>();var people=new List<string>();
            string key=Key(text,numbers,people);
            if(!table.TryGetValue(key,out string pattern))
            {
                // Only names, numbers and signs: nothing else needs translating.
                if(Regex.IsMatch(key,"[A-Za-z]")) return null;
                pattern=key;
            }
            int number=0,person=0;
            return slots.Replace(pattern,m=>
            {
                bool digit=m.Groups[1].Value=="#";
                var from=digit?numbers:people;
                int i=m.Groups[2].Length>0?m.Groups[2].Value[0]-'1':digit?number++:person++;
                return i>=0 && i<from.Count?from[i]:"";
            });
        }
    }

    // Every label in the game. It translates what it is given.
    public sealed class Caption : Text
    {
        public override string text { get=>base.text; set=>base.text=Words.Say(value); }

        // Unity breaks lines only at spaces, which Chinese does not have. Find the largest size whose lines fit the box.
        public void Fold(string english,float width,float height)
        {
            string said=Words.Say(english);
            int size=resizeTextForBestFit?resizeTextMaxSize:fontSize,least=Mathf.Min(size,9);
            for(;;size--)
            {
                string folded=Break(said,width/size,out int lines);
                if(size>least && lines*size*1.2f>height) continue;
                resizeTextForBestFit=false;fontSize=size;base.text=folded;
                return;
            }
        }
        static bool Wide(char c)=>c>=0x2E80;
        static string Break(string text,float room,out int lines)
        {
            var made=new System.Text.StringBuilder();
            float used=0;
            int cut=-1;
            lines=1;
            foreach(char c in text)
            {
                if(c=='\n'){made.Append(c);used=0;cut=-1;lines++;continue;}
                // A line may end before a wide character or after a space, but never before punctuation.
                bool closing="，。！？；：、）”’%".IndexOf(c)>=0;
                if(Wide(c) && !closing || made.Length>0 && made[made.Length-1]==' ') cut=made.Length;
                used+=Wide(c)?1:.58f;
                made.Append(c);
                if(used<=room || cut<0) continue;
                made.Insert(cut,'\n');lines++;
                used=0;
                for(int i=cut+1;i<made.Length;i++) used+=Wide(made[i])?1:.58f;
                cut=-1;
            }
            return made.ToString();
        }
    }
}

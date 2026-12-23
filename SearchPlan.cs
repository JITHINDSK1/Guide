using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Automation;

partial class Guide {
    sealed class SearchPlan {
        public string Terms;
        public string Next;
        public string Goal(){
            return "The Brave search for \""+Terms+"\" was already submitted. Do not search again. "+
                "Use the results to navigate to the official site when needed. Remaining user instruction: "+Next+
                ". Complete the remaining instruction, not just the search. If sign-in is needed, STOP and ask the user to sign in. Never enter credentials or change account settings.";
        }
    }
    static SearchPlan SplitSearch(string raw){
        string s=raw.Trim().Replace('“','"').Replace('”','"');
        bool quoted=false;
        var split=new Regex(@"(?:\s+(?:and\s+(?:then\s+)?|then\s+|after that\s+)|\s*[,;]\s*(?:and\s+)?(?:then\s+)?|\.\s+)(?:please\s+)?(?=(?:open(?!\s+source\b)|click|select|visit|navigate|go to|show me|find|log in|sign in|check|view|play|watch|download|read|summari[sz]e|choose|scroll|filter|sort|search|look for|tell me|take me|bring up|access|send|post|buy|delete|type|fill|change|edit|copy|save|compare|explain|get|follow)\b)",RegexOptions.IgnoreCase);
        int start=0;
        foreach(Match m in split.Matches(s)){
            for(int i=start;i<m.Index;i++)if(s[i]=='"')quoted=!quoted;
            start=m.Index;
            if(quoted)continue;
            var terms=s.Substring(0,m.Index).Trim().Trim('"').Trim();
            if(terms.Length==0)throw new Exception("What should I search for?");
            return new SearchPlan{Terms=terms,Next=s.Substring(m.Index+m.Length).Trim()};
        }
        return new SearchPlan{Terms=s.Trim('"')};
    }
    static bool ResultsVisible(IntPtr browser,string terms){
        var root=AutomationElement.FromHandle(browser);
        var title=root.Current.Name;
        var words=terms.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        if(words.Length>0 && title.IndexOf(words[0],StringComparison.OrdinalIgnoreCase)>=0 &&
            Regex.IsMatch(title,@"search|google|bing|duckduckgo",RegexOptions.IgnoreCase))return true;
        var address=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit))
            .Cast<AutomationElement>().FirstOrDefault(IsAddress);
        var url=Uri.UnescapeDataString(ValueOf(address).Replace('+',' '));
        return Regex.IsMatch(url,@"[?&](?:q|query|text|p)=") && url.IndexOf(terms,StringComparison.OrdinalIgnoreCase)>=0;
    }
    async Task<string> ContinueSearch(IntPtr browser,SearchPlan task,int run){
        Show("Waiting for results · "+task.Terms);
        for(int i=0;i<18;i++){
            await Task.Delay(450);CheckRun(run);Guard(browser);
            if(!await Task.Run(()=>ResultsVisible(browser,task.Terms)))continue;
            await Task.Delay(700);CheckRun(run);Guard(browser);
            return await Plan(browser,task.Goal(),run,false,true,task.Next);
        }
        return "Couldn't verify the results. Continue with /drive "+task.Next;
    }
}

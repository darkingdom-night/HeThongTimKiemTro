using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace HeThongTimKiemTro.Services;

// Multinomial Naive Bayes: learns token likelihoods from labelled examples.
// No external API or predefined question-to-answer mapping is used to classify intent.
public sealed class ChatIntentModel
{
    private sealed record Corpus(Dictionary<string,string[]> Train, Dictionary<string,string[]> Test);
    private sealed record ClassStats(string Label,int Docs,int Total,Dictionary<string,int> Counts);
    private readonly HashSet<string> vocabulary = new(StringComparer.Ordinal);
    private readonly ClassStats[] classes;
    private readonly int trainCount;
    private readonly Dictionary<string,string[]> test;
    public record Intent(string Label,double Confidence,int KnownTokens);

    public ChatIntentModel(IWebHostEnvironment env)
    {
        var json = File.ReadAllText(Path.Combine(env.ContentRootPath,"Data","chat-intents.json"));
        var corpus = JsonSerializer.Deserialize<Corpus>(json,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})
            ?? throw new InvalidOperationException("Không đọc được dữ liệu huấn luyện chatbot.");
        test=corpus.Test;
        var built=new List<ClassStats>();
        foreach(var entry in corpus.Train.OrderBy(x=>x.Key,StringComparer.Ordinal)){
            var tokens=entry.Value.SelectMany(Tokens).ToArray();
            var counts=tokens.GroupBy(x=>x,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Count(),StringComparer.Ordinal);
            vocabulary.UnionWith(counts.Keys);
            built.Add(new(entry.Key,entry.Value.Length,tokens.Length,counts));
        }
        classes=built.ToArray();
        trainCount=classes.Sum(c=>c.Docs);
        if(classes.Length<2||trainCount<2)throw new InvalidOperationException("Dữ liệu phân loại ý định không đủ.");
    }
    public static string Normalize(string input)
    {
        var sb=new StringBuilder();
        foreach(char c in input.ToLowerInvariant().Replace('đ','d').Replace('²','2').Normalize(NormalizationForm.FormD))
            if(CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark)sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
    public static string[] Tokens(string input)
    {
        var words=Regex.Matches(Normalize(input),@"[a-z0-9]+").Select(m=>m.Value).ToArray();
        return words.Concat(words.Zip(words.Skip(1),(a,b)=>a+"_"+b)).ToArray();
    }
    public Intent Classify(string input)
    {
        var tokens=Tokens(input).Where(vocabulary.Contains).ToArray();
        if(tokens.Length==0)return new("unknown",0,0);
        var scored=classes.Select(c=>new {
            c.Label, Log=Math.Log((double)c.Docs/trainCount)+tokens.Sum(t=>Math.Log((c.Counts.GetValueOrDefault(t)+1d)/(c.Total+vocabulary.Count)))
        }).OrderByDescending(x=>x.Log).ToArray();
        var max=scored[0].Log;
        var confidence=1d/scored.Sum(x=>Math.Exp(x.Log-max));
        // Unseen vocabulary and weak evidence are not treated as a confirmed intent.
        var label=confidence<.35 || (tokens.Length==1&&confidence<.55)?"unknown":scored[0].Label;
        return new(label,Math.Round(confidence,4),tokens.Length);
    }
    public object Metrics()
    {
        var labels=classes.Select(c=>c.Label).ToArray();
        var names=labels.Append("unknown").ToArray();
        var matrix=labels.ToDictionary(l=>l,l=>names.ToDictionary(n=>n,n=>0));
        int correct=0,total=0;
        foreach(var kv in test)
            foreach(var text in kv.Value){
                var predicted=Classify(text).Label;total++;
                if(kv.Key==predicted)correct++;
                matrix[kv.Key][predicted]++;
            }
        return new {algorithm="Multinomial Naive Bayes",classCount=classes.Length,classes=labels,trainCount,testCount=total,accuracy=total==0?0:Math.Round((double)correct/total,4),correct,vocabularySize=vocabulary.Count,confusionMatrix=matrix,note="Kiểm tra trên câu mẫu tự xây dựng, tách khỏi tập huấn luyện; không phải kiểm thử người dùng thực tế."};
    }
}

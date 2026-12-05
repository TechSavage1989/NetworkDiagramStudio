using NetworkDiagramStudio;
using System.Security.Cryptography;
using System.Text.Json;

static void Test(bool ok) { if (!ok) throw new Exception("Policy test failed."); }
static void Reject(Action f) { try { f(); } catch (InvalidDataException) { return; } throw new Exception("Expected rejection."); }
var tag="v0.1.1-preview.1";
var hash=new string('a',64);
string Feed(string url,string digest,long size=10) => JsonSerializer.Serialize(new[]{new {draft=false,tag_name=tag,body="Test",assets=new[]{new{name=Policy.Asset,browser_download_url=url,digest,size}}}});
var good=Feed(Policy.AssetUri(tag).ToString(),"sha256:"+hash);
Test(Policy.Select(good,"0.1.0-preview.1")?.Tag==tag);
Test(Policy.Select(good,"0.1.1")==null && Policy.Select(good,"0.1.0")==null);
Test(Policy.Select(good,"0.1.1-preview.1")==null);
Test(Policy.LatestPublished(good,"0.1.2-preview.1")==tag);
Test(Policy.LatestPublished(good,"0.1.0")==null);
Test(Policy.Parse("v0.1.1-preview.2")!.Value.CompareTo(Policy.Parse("v0.1.1-preview.10")!.Value)<0);
Reject(()=>Policy.Select(Feed("https://example.com/app.exe","sha256:"+hash),"0.1.0-preview.1"));
Reject(()=>Policy.Select(Feed(Policy.AssetUri(tag).ToString(),"md5:"+hash),"0.1.0-preview.1"));
Reject(()=>Policy.Select(Feed(Policy.AssetUri(tag).ToString(),"sha256:"+hash,Policy.MaxExe+1),"0.1.0-preview.1"));
foreach(var candidate in new[]{"http://release-assets.githubusercontent.com/x","https://release-assets.githubusercontent.com.evil.test/x","https://user@objects.githubusercontent.com/x","https://objects.githubusercontent.com:8000/x"}) Test(!Policy.SafeRedirect(new Uri(candidate)));
Test(Policy.SafeRedirect(new Uri("https://release-assets.githubusercontent.com/file")));
// Repository move to the TechSavageWorks organization: both owners are accepted exactly; any other owner is refused.
string Asset(string owner,string t) => $"https://github.com/{owner}/NetworkDiagramStudio/releases/download/{t}/NetworkDiagramStudio.exe";
Test(Policy.AssetUri(tag).AbsoluteUri==Asset("TechSavage1989",tag));
Test(Policy.Select(Feed(Asset("TechSavage1989",tag),"sha256:"+hash),"0.1.0-preview.1")?.Tag==tag);
Test(Policy.Select(Feed(Asset("TechSavageWorks",tag),"sha256:"+hash),"0.1.0-preview.1")?.Tag==tag);
foreach(var owner in new[]{"evil","techsavageworks","TechSavageWorks.evil","TechSavageWorks/NetworkDiagramStudio/../evil"}) Reject(()=>Policy.Select(Feed(Asset(owner,tag),"sha256:"+hash),"0.1.0-preview.1"));
Reject(()=>Policy.Select(Feed(Asset("TechSavageWorks","v0.1.1-preview.2"),"sha256:"+hash),"0.1.0-preview.1"));
Test(Policy.SafeRedirect(new Uri(Asset("TechSavageWorks",tag)),tag) && Policy.SafeRedirect(new Uri(Asset("TechSavage1989",tag)),tag));
Test(Policy.SafeRedirect(new Uri("https://release-assets.githubusercontent.com/file"),tag));
foreach(var candidate in new[]{Asset("evil",tag),Asset("TechSavageWorks","v0.1.1-preview.2"),Asset("TechSavageWorks",tag).Replace("https:","http:"),Asset("TechSavageWorks",tag).Replace("github.com","github.com.evil.test"),Asset("TechSavageWorks",tag)+"?x=1","https://github.com/TechSavageWorks/NetworkDiagramStudio/archive/main.zip"})
    Test(!Policy.SafeRedirect(new Uri(candidate),tag));
foreach(var candidate in new[]{"https://api.github.com/repositories/1447863764/releases?per_page=20","https://api.github.com/repositories/1447863764/releases","https://api.github.com/repos/TechSavageWorks/NetworkDiagramStudio/releases?per_page=20","https://api.github.com/repos/TechSavage1989/NetworkDiagramStudio/releases?per_page=20"})
    Test(Policy.SafeFeedRedirect(new Uri(candidate)));
foreach(var candidate in new[]{"http://api.github.com/repositories/1447863764/releases?per_page=20","https://api.github.com.evil.test/repositories/1/releases","https://user@api.github.com/repositories/1/releases","https://api.github.com:8443/repositories/1/releases",
    "https://api.github.com/repositories/abc/releases","https://api.github.com/repositories/1/releases/../../evil","https://api.github.com/repositories/1/tags","https://api.github.com/repos/evil/NetworkDiagramStudio/releases?per_page=20",
    "https://api.github.com/repos/TechSavageWorks/Other/releases","https://api.github.com/repos/techsavageworks/NetworkDiagramStudio/releases","https://api.github.com/repositories/1/releases?per_page=100","https://github.com/repositories/1/releases"})
    Test(!Policy.SafeFeedRedirect(new Uri(candidate)));
if(args.Length==2){ var path=args[0];var release=new Release(args[1], Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant(),new FileInfo(path).Length,""); Policy.Verify(path,release); Reject(()=>Policy.Verify(path,release with{Digest=hash}));Reject(()=>Policy.Verify(path,release with{Tag="v9.9.9"})); }
Console.WriteLine("Release policy, version ordering, allowlists, digest, size and binary identity tests passed.");

var tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
try {
    int calls=0;
    using var client=new Updater(new FakeHandler(req=>{
        calls++;
        if(calls==2){Test(req.Headers.IfNoneMatch.Single().Tag=="\"one\"");return new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.NotModified);}
        if(calls==3){var limited=new HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests);limited.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(90));return limited;}
        var response=new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent("[]")};response.Headers.ETag=new System.Net.Http.Headers.EntityTagHeaderValue("\"one\"");return response;
    }),tmp);
    Test((await client.Check(TimeSpan.Zero))!.Contains("No newer release"));
    Test(client.Report.Contains(Policy.Feed.ToString()) && client.Report.Contains(Policy.Current) && client.Report.Contains("200 OK") && File.ReadAllText(Path.Combine(tmp,"last-update-check.txt")).Contains("No newer release"));
    Test(await client.Check(TimeSpan.FromSeconds(30))==null && calls==1);
    Test((await client.Check(TimeSpan.Zero))!.Contains("No newer release"));
    Test((await client.Check(TimeSpan.Zero))!.Contains("limited"));
    Test((await client.Check(TimeSpan.Zero))!.Contains("paused") && calls==3);
    Test((await client.Check(TimeSpan.Zero,true))!.Contains("paused") && calls==3);
    using var fail=new Updater(new FakeHandler(_=>throw new HttpRequestException("offline")),Path.Combine(tmp,"offline"));
    Test((await fail.Check(TimeSpan.Zero))!.Contains("Could not check"));
    int retries=0;
    using var recover=new Updater(new FakeHandler(_=>{
        if(++retries==1)throw new HttpRequestException("offline");
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent("[]")};
    }),Path.Combine(tmp,"recover"));
    Test((await recover.Check(TimeSpan.Zero))!.Contains("Could not check"));
    Test((await recover.Check(TimeSpan.Zero))!.Contains("paused") && retries==1);
    Test((await recover.Check(TimeSpan.Zero,true))!.Contains("No newer release") && retries==2);
    using var ahead=new Updater(new FakeHandler(_=>new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(good.Replace(tag,"v0.0.1"))}),Path.Combine(tmp,"ahead"));
    Test((await ahead.Check(TimeSpan.Zero))!.Contains("ahead of the published feed") && ahead.Report.Contains("Latest published 0.0.1"));
    Console.WriteLine("ETag, 304 cache reuse, offline status, cooldown and Retry-After tests passed.");
    HttpResponseMessage Moved(string to){var r=new HttpResponseMessage(System.Net.HttpStatusCode.MovedPermanently);r.Headers.Location=new Uri(to);return r;}
    var movedFeed="https://api.github.com/repositories/1447863764/releases?per_page=20";
    var seen=new List<string>();
    using var moved=new Updater(new FakeHandler(req=>{
        seen.Add(req.RequestUri!.AbsoluteUri);
        if(req.RequestUri==Policy.Feed)return Moved(movedFeed);
        var feed=new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(Feed(Asset("TechSavageWorks","v9.0.0"),"sha256:"+hash).Replace(tag,"v9.0.0"))};
        feed.Headers.ETag=new System.Net.Http.Headers.EntityTagHeaderValue("\"moved\"");return feed;
    }),Path.Combine(tmp,"moved"));
    Test((await moved.Check(TimeSpan.Zero))!.Contains("Available 9.0.0") && seen.SequenceEqual(new[]{Policy.Feed.AbsoluteUri,movedFeed}));
    using var ownerPath=new Updater(new FakeHandler(req=>req.RequestUri==Policy.Feed?Moved("https://api.github.com/repos/TechSavageWorks/NetworkDiagramStudio/releases?per_page=20"):new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent("[]")}),Path.Combine(tmp,"owner-path"));
    Test((await ownerPath.Check(TimeSpan.Zero))!.Contains("No newer release"));
    using var evilFeed=new Updater(new FakeHandler(req=>req.RequestUri==Policy.Feed?Moved("https://api.github.com/repos/evil/NetworkDiagramStudio/releases?per_page=20"):new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent("[]")}),Path.Combine(tmp,"evil-feed"));
    Test((await evilFeed.Check(TimeSpan.Zero))!.Contains("Unexpected release feed redirect"));
    int loops=0;
    using var loopFeed=new Updater(new FakeHandler(_=>{loops++;return Moved(movedFeed);}),Path.Combine(tmp,"loop-feed"));
    Test((await loopFeed.Check(TimeSpan.Zero))!.Contains("Too many release feed redirects") && loops==3);
    // The download starts at the original owner's URL, may move to TechSavageWorks, then to GitHub's asset host.
    var hops=new List<string>();
    using var movedAsset=new Updater(new FakeHandler(req=>{
        var url=req.RequestUri!.AbsoluteUri; hops.Add(url);
        if(req.RequestUri==Policy.Feed)return new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(Feed(Asset("TechSavageWorks","v9.0.0"),"sha256:"+hash).Replace(tag,"v9.0.0"))};
        if(url==Asset("TechSavage1989","v9.0.0"))return Moved(Asset("TechSavageWorks","v9.0.0"));
        if(url==Asset("TechSavageWorks","v9.0.0")){var r=new HttpResponseMessage(System.Net.HttpStatusCode.Found);r.Headers.Location=new Uri("https://release-assets.githubusercontent.com/file");return r;}
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(new byte[10])};
    }),Path.Combine(tmp,"moved-asset"));
    Test((await movedAsset.Check(TimeSpan.Zero))!.Contains("Available 9.0.0"));
    try{await movedAsset.Download(new Progress<int>());throw new Exception("Expected verification failure.");}catch(InvalidDataException e){Test(e.Message.Contains("SHA-256"));}
    Test(hops.Last()=="https://release-assets.githubusercontent.com/file" && hops.Count==4);
    using var evilAsset=new Updater(new FakeHandler(req=>req.RequestUri==Policy.Feed?new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(Feed(Asset("TechSavage1989","v9.0.0"),"sha256:"+hash).Replace(tag,"v9.0.0"))}:Moved(Asset("evil","v9.0.0"))),Path.Combine(tmp,"evil-asset"));
    Test((await evilAsset.Check(TimeSpan.Zero))!.Contains("Available 9.0.0"));
    try{await evilAsset.Download(new Progress<int>());throw new Exception("Expected redirect rejection.");}catch(InvalidDataException e){Test(e.Message.Contains("Unexpected download redirect"));}
    Console.WriteLine("Repository move: both owners, /repositories/<id> feed redirect, redirect limits and refused owners passed.");
} finally{if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
sealed class FakeHandler(Func<HttpRequestMessage,HttpResponseMessage> send) : HttpMessageHandler {
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Task.FromResult(send(request));
}

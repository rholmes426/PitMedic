using System.Text;
using PitMedic.Models;
using PitMedic.Services;

internal static class DecemberRepairTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }
    private static void Refuse(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or OperationCanceledException or InvalidDataException or UnauthorizedAccessException)
        { checks++; return; }
        throw new Exception("Expected a safe stop.");
    }

    public static void Run()
    {
        var docs = Directory.CreateTempSubdirectory("DecemberRepairTests-").FullName;
        try
        {
            Profiles(docs);
            DisplayRequests(docs);
            Settings(docs);
            Content();
            Service();
            if (OperatingSystem.IsWindows()) Attributes(docs);
            Console.WriteLine($"December repair tests passed ({checks} checks).");
        }
        finally
        {
            foreach (var f in Directory.EnumerateFiles(docs, "*", SearchOption.AllDirectories))
                File.SetAttributes(f,FileAttributes.Normal);
            Directory.Delete(docs,true);
        }
    }

    private static void Profiles(string docs)
    {
        const GameKind ams = GameKind.Automobilista2;
        const GameKind rr = GameKind.RaceRoom;
        var profiles = Path.Combine(docs,"Automobilista 2","savegame");
        Directory.CreateDirectory(Path.Combine(profiles,"123"));
        foreach (var t in ProfileRecovery.Targets(ams,docs).Where(t=>t.Id!="ams2-graphics-reset"))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(t.PathName)!);
            File.WriteAllText(t.PathName, "original");
        }
        foreach (var t in ProfileRecovery.Targets(ams,docs).Where(t=>t.Id!="ams2-graphics-reset"))
        {
            var name = Path.GetFileName(t.Name);
            Check(ProfileRecovery.Ams(["failed to read " + name],docs)?.Id == t.Key,"One implicated file");
            Check(ProfileRecovery.Ams(["no failure reading " + name],docs) is null,"Negated failure");
            ProfileRecovery.Execute(ams,t.Key,default,docs);
            Check(!File.Exists(t.PathName) && ProfileRecovery.Targets(ams,docs).Count(x=>x.Exists(""))==5,"Five intact decoys");
            File.WriteAllText(t.PathName,"later");
            Refuse(()=>ProfileRecovery.Execute(ams,t.Key,default,docs));
            ProfileRecovery.Execute(ams,t.Key+"-restore",default,docs);
            Check(File.ReadAllText(t.PathName)=="original" && Directory.GetFiles(Path.GetDirectoryName(t.PathName)!,name+".PitMedic-replaced-*").Length==1,"Keep replacement");
        }
        Check(ProfileRecovery.Ams(["cannot read openvrsettings.xml and oculussettings.xml"],docs) is null,"Different runtimes");
        Check(ProfileRecovery.Ams(["cannot read backup/default.sav"],docs) is null,"Archived path");
        Directory.CreateDirectory(Path.Combine(profiles,"456"));
        Check(ProfileRecovery.Ams(["failed to load default.sav"],docs) is null,"Ambiguous account");
        var selected = ProfileRecovery.Targets(ams,docs).Single(t=>t.Name.StartsWith("123") && t.Name.EndsWith("default.sav"));
        Refuse(()=>ProfileRecovery.Execute(ams,selected.Key,new CancellationToken(true),docs));
        ProfileRecovery.Execute(ams,selected.Key,default,docs);
        Check(!File.Exists(selected.PathName),"Explicit account");
        var parent = Path.Combine(docs,"My Games","SimBin");
        var name2 = "RaceRoom Racing Experience Install 2";
        Directory.CreateDirectory(Path.Combine(parent,name2,"BrowserData"));
        Check(ProfileRecovery.RaceRoom("raceroom-browser-reset",docs)?.Id.Contains('@')==true,"Numbered-only root");
        Directory.CreateDirectory(Path.Combine(parent,"RaceRoom Racing Experience","BrowserData"));
        Check(ProfileRecovery.RaceRoom("raceroom-browser-reset",docs) is null,"Ambiguous RaceRoom");
        foreach (var t in ProfileRecovery.Targets(rr,docs).Where(t=>!t.Folder))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(t.PathName)!);
            File.WriteAllText(t.PathName,"data");
        }
        var objects = ProfileRecovery.Targets(rr,docs).Where(t=>t.Id!="raceroom-profile-reset").ToArray();
        foreach (var t in objects)
        {
            ProfileRecovery.Execute(rr,t.Key,default,docs);
            Check(objects.Count(x=>x.Exists(""))==5 && !t.Exists(""),"Single RaceRoom object");
            ProfileRecovery.Execute(rr,t.Key+"-restore",default,docs);
        }
    }

    private static void DisplayRequests(string docs)
    {
        var local = Directory.CreateDirectory(Path.Combine(docs, "LocalAppData")).FullName;
        foreach (var game in new[] { GameKind.Automobilista2, GameKind.AssettoCorsaCompetizione })
        {
            var id = game == GameKind.Automobilista2 ? "ams2-graphics-reset" : "acc-game-user-settings-reset";
            var target = ProfileRecovery.Targets(game, docs, local).Single(t => t.Id == id);
            Directory.CreateDirectory(Path.GetDirectoryName(target.PathName)!);
            var decoy = Path.Combine(Path.GetDirectoryName(target.PathName)!, "unrelated-config.txt");
            File.WriteAllText(target.PathName, "original-display");
            File.WriteAllText(decoy, "untouched");
            var option = target.Option(false);
            Check(option.Title.Contains(Path.GetFileName(target.PathName)) && option.Description.Contains("Other profiles"), "Explicit display-only request");
            if (game == GameKind.Automobilista2)
                Check(ProfileRecovery.Ams(["failed to read graphicsconfigdx11.xml"], docs) is null, "No new automatic profile selector");
            Refuse(() => ProfileRecovery.Execute(game, target.Key, new CancellationToken(true), docs, local));
            Check(File.ReadAllText(target.PathName) == "original-display", "Cancelled before mutation");
            ProfileRecovery.Execute(game, target.Key, default, docs, local);
            Check(!File.Exists(target.PathName) && File.ReadAllText(target.PathName + ".PitMedic-original") == "original-display", "Preserve one display file");
            File.WriteAllText(target.PathName, "new-display");
            Refuse(() => ProfileRecovery.Execute(game, target.Key, default, docs, local));
            Check(File.ReadAllText(target.PathName) == "new-display", "Never overwrite first backup");
            ProfileRecovery.Execute(game, target.Key + "-restore", default, docs, local);
            Check(File.ReadAllText(target.PathName) == "original-display"
                && Directory.GetFiles(Path.GetDirectoryName(target.PathName)!,Path.GetFileName(target.PathName)+".PitMedic-replaced-*").Single() is var replacement
                && File.ReadAllText(replacement) == "new-display" && File.ReadAllText(decoy) == "untouched", "Restore original, preserve replacement and unrelated file");
        }
    }

    private static void Settings(string docs)
    {
        static byte[] Bytes(string s) => Encoding.UTF8.GetBytes(s);
        Check(RepairPlanner.IsSteamLock("Steam update failed: content file locked")
            && !RepairPlanner.IsSteamLock("content file locked resolved"),"Only active file locks");
        Check(RepairPlanner.TryCreateFromIncident(new IncidentRecord { Game="Le Mans Ultimate",
            Classification = new("Application fault",90,"",["failed to parse UserData/config_dx11.ini"]),
            RecommendedRepair = new RepairPlan { Id=ScoutSettings.Dx11 } })?.Id == ScoutSettings.Dx11,"LMU saved evidence");
        Check(!ProfileRecovery.Dx11Failure("failed to read archived/config_dx11.ini"),"Archive cannot qualify");
        var backups = Directory.CreateDirectory(Path.Combine(docs,"Backups")).FullName;
        string Run(string id) => ScopedConfigurationRepair.Execute(id,docs,Path.Combine(backups,Guid.NewGuid().ToString("N")),backups,default);
        foreach (var screen in "01") foreach (var border in "01")
        {
            var body = $"[Display]\r\nfullScreen={screen} ; previous\r\nborder={border}\r\nwidth=1920\r\n";
            var expected = body.Replace("fullScreen=1","fullScreen=0").Replace("border=1","border=0");
            byte[] Encode(string s) => Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(s)).ToArray();
            Check(ScoutSettings.Borderless(Encode(body)).SequenceEqual(Encode(expected)),"Preserve geometry, encoding and comments");
        }
        Refuse(()=>ScoutSettings.Borderless(Bytes("[Display]\nborder=1")));
        Refuse(()=>ScoutSettings.Borderless(Bytes("[Display]\nborder=1\nborder=0\nfullScreen=1")));
        string Edit(string s) => Encoding.UTF8.GetString(ScoutSettings.Edit(Bytes(s),"use2"));
        const string farm = "[Misc]\nexcludeIPv6OnFarms=";
        Check(Edit(farm+"apse2  ; keep")==farm+"apse2,use2  ; keep","Merge one farm");
        Check(Edit(farm+"use2")==farm+"use2" && Edit(farm)==farm+"use2","Idempotent or empty");
        Check(Edit("[Misc]\n[Other]\n")==farm+"use2\n[Other]\n","Insert in one section");
        foreach(var bad in new[]{farm+"euc1,euc1",farm+"bad",farm+"\n[Misc]",farm+"\nexcludeIPv6OnFarms=use2","[Other]"})
            Refuse(()=>Edit(bad));
        Refuse(()=>ScoutSettings.Edit(Bytes("[iRacingService]\n[iRacingService]\n")));
        var core = Path.Combine(docs,"core.ini");
        Run(ScoutSettings.Boot);
        var created = File.ReadAllText(core);
        File.AppendAllText(core,"another=1");
        Refuse(()=>Run(ScoutSettings.Boot+"-restore"));
        File.WriteAllText(core,created);
        Run(ScoutSettings.Boot+"-restore");
        Check(!File.Exists(core),"Undo only unchanged creation");
        File.WriteAllText(core,"[iRacingService]\ndependOnLanManWorkstation=0\n");
        Run(ScoutSettings.Boot);
        Check(File.ReadAllText(core).Contains("Workstation=1"),"Edit boot key");
        Run(ScoutSettings.Boot+"-restore");
        Check(File.ReadAllText(core).Contains("Workstation=0"),"Restore previous boot key");
        var archive = Directory.CreateDirectory(Path.Combine(docs,"archive")).FullName;
        var active = Path.Combine(docs,"config_dx11.ini");
        File.WriteAllText(active,"active");
        File.WriteAllText(Path.Combine(archive,"config_dx11.ini"),"old");
        Run(ScoutSettings.Dx11);
        Check(!File.Exists(active) && File.ReadAllText(Path.Combine(archive,"config_dx11.ini"))=="old","LMU archive untouched");
        Run(ScoutSettings.Dx11+"-restore");
        File.WriteAllText(Path.Combine(docs,"dx11_config.ini"),"alternate");
        Refuse(()=>Run(ScoutSettings.Dx11));
        Check(File.ReadAllText(active)=="active","Competing name is blocked");
    }

    private static void Content()
    {
        foreach (var value in new[]{ "Loading Error: 3","Loading Error (49)","Loading Error #62" })
            Check(IRacingSingleContentPolicy.Code([value]) is "3" or "49" or "62","Exact token");
        foreach (var value in new[]{"Loading Error 30","Loading Error 490","Loading Error 3.2","No loading error 3","Loading Error 3 resolved","Loading Error 3 and Loading Error 49",@"C:\Loading Error 3"})
            Check(IRacingSingleContentPolicy.Code([value]) is not ("3" or "49"),"Reject misleading evidence");
        Check(IRacingSingleContentPolicy.Create(["Loading Error 62 tracks/spa/file","tracks/unrelated/file"],true)?.AffectedContentRelativePaths.Single()=="tracks/spa","Track 62");
        Check(IRacingSingleContentPolicy.Create(["Loading Error 62","tracks/unrelated/file"],true) is null,"No inferred path");
        Check(IRacingSingleContentPolicy.Create(["Loading Error 71 cars/bmw/file"],true) is null,"No guessed field");
    }

    private static void Service()
    {
        bool state = true;
        using var cancel = new CancellationTokenSource();
        void Run(Func<CancellationToken,Task> work, CancellationToken token = default, bool start = false)
            => IRacingServiceRecovery.Run(start,()=>state,v=>state=v,work,token).GetAwaiter().GetResult();
        Refuse(()=>Run(t=>{cancel.Cancel();t.ThrowIfCancellationRequested();return Task.CompletedTask;},cancel.Token));
        Check(state,"Independent restart after cancellation");
        Refuse(()=>Run(_=>throw new IOException("handoff")));
        Check(state,"Failed handoff restored");
        state=false;
        Run(_=>Task.CompletedTask);
        Check(!state,"Stopped stays stopped");
        Run(_=>Task.CompletedTask,default,true);
        Check(state,"Explicit start");
        Refuse(()=>IRacingServiceRecovery.Run(false,()=>state,v=>{if(v) throw new IOException("start failed");state=v;},_=>Task.CompletedTask,default).GetAwaiter().GetResult());
    }

    private static void Attributes(string docs)
    {
        var first = Path.Combine(docs,"settings.db");
        var second = Path.Combine(docs,"settings.backup");
        foreach (var path in new[]{first,second})
        {
            File.WriteAllText(path,"data");
            File.SetAttributes(path,FileAttributes.ReadOnly|FileAttributes.Hidden);
        }
        int changes = 0;
        var storage = Path.Combine(docs,"journal");
        Refuse(()=>GHubSettings.Apply(docs,storage,false,default,()=>{if(++changes==2)throw new IOException("busy");}));
        Check(File.GetAttributes(first).HasFlag(FileAttributes.ReadOnly),"First change rolled back");
        GHubSettings.Apply(docs,storage,true,default);
        GHubSettings.Apply(docs,storage,false,default);
        Check(File.GetAttributes(first)==FileAttributes.Hidden && File.ReadAllText(second)=="data","Flags only");
        File.SetAttributes(first,FileAttributes.Archive);
        GHubSettings.Apply(docs,storage,true,default);
        Check(File.GetAttributes(first)==(FileAttributes.Archive|FileAttributes.ReadOnly),"Preserve later flags");
        GHubSettings.Apply(docs,storage,false,default);
        File.Move(first,first+".old");
        File.WriteAllText(first,"different");
        Refuse(()=>GHubSettings.Apply(docs,storage,true,default));
    }
}

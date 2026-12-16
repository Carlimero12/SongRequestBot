namespace SongRequestBot;
using System;
using System.Text.Json;
using System.IO;
using System.Dynamic;

public class ConfigFile()
{
    //Twitch and main-----------------------------------------
    public required string StreamerName { get; set; }
    public required string token { get; set; }
    public string StartupMSG { get; set; } = "SongRequests";
    public List<string> denyList { get; set; } = [];

    //discord-------------------------------------------------
    public required string username { get; set; }
    public required ulong streamerID {get; set;}
    public required string discordToken { get; set; }
    public ulong CommandChannel { get; set; } = 1564658081231540274;
    
    //TwitchApi-----------------------------------------------
    public string StreamerNumericID {get;set;} = "fb";
    public string accessToken {get; set;} = "fb";
    public string refreshToken {get; set;} = "fb";
    public string TWITCHAPICLIENTKEY {get;set;} ="fb";
    public string CLIENTSECRET {get;set;} ="fb";

    //YtApi----------------------------------------------------
    public int maxSongLenght { get; set; } = -1;
    public required string ytPlaylist { get; set; }
    public string YTPlaylist_PrivacyStatus {get; set;} = "unlisted";
    public required int maxSongs { get; set; }
    public int MaxVidLenghtSec { get; set; } = 5*60;
    public List<string>  SR_Random_IDS {get; set;} = [
        "7jkFmkucGw0",
        "LMeluRz2wv4",
        "CgayKlnjmMg",
        "52i14wYBef8",
        "hHtv2XMZlKs",
        "LACbVhgtx9I",
    ];

    // VerUsers for api
    public List<string> ver_Users {get;set;} = [];
}
public class TLIBSecrets
{
    static string dirpath = AppDomain.CurrentDomain.BaseDirectory;
    static string MAINconfPath = Path.Combine(dirpath, "config.json");
    static string subConfDir = subConfDirINIT();
    static string subConfDirINIT()
    {
        string pa = Path.Combine(dirpath, "SubConf/");
        if (!Directory.Exists(pa))
        {
            Directory.CreateDirectory(pa);
        }
        return pa;
    }
    public static List<string> Streamers =[];
    public static Dictionary<ulong, string> DiscordRegister = new() {
        {0000000000000000000, "def"}
    };
    public static Dictionary<string, string> PathRegister = PathInitReg();
    public static Dictionary<string, string> PathInitReg()
    {
        if (!File.Exists("config.json"))
        {
            ConfigGenerator.ConfigCLI();
            throw new Exception("First setup forces restart");
        }

        Dictionary <string, string> tempREG = new()
        {
            { "main", MAINconfPath }
        };
        foreach(string cd in Directory.GetDirectories(subConfDir))
        {
            string cdr = Path.GetFullPath(Path.Join(cd, "config.json"));
            if (File.Exists(Path.Join(cd, "config.json")))
            {
                string dirname = Path.GetDirectoryName(cdr);
                dirname = dirname.Split(Path.GetFullPath(subConfDir))[1]; 
                Console.WriteLine(cdr);
                dirname ??= "fallback";
                string configFileContent2 = File.ReadAllText(cdr);
                try {
                    JsonSerializerOptions @options2 = new()
                    {
                        WriteIndented = true
                    };
                    ConfigFile shortT = JsonSerializer.Deserialize<ConfigFile>(configFileContent2);
                    File.WriteAllText(cdr, JsonSerializer.Serialize<ConfigFile>(shortT, @options2));
                    DiscordRegister.Add(shortT.streamerID, shortT.StreamerName);
                    Streamers.Add(shortT.StreamerName);

                }
                catch (JsonException e) {
                    Console.WriteLine($"-------------ERROR WITH CONFIG AT: {cdr}-------------\n {e}");
                    if (!File.Exists(Path.Join(cdr, "error.txt"))) File.Create(Path.GetFullPath(Path.Join(cd, "error.txt")));
                    File.AppendAllText(Path.GetFullPath(Path.Join(cd, "error.txt")), $"-------------ERROR WITH CONFIG AT: {cdr}-------------\n {e}");
                    Console.ReadLine(); }
                finally {tempREG.Add(dirname.ToLower(), cdr);}
            }
        }
        string configFileContent = File.ReadAllText(MAINconfPath);
        ConfigFile tempconf = JsonSerializer.Deserialize<ConfigFile>(configFileContent);
        tempREG.Add(tempconf.StreamerName, MAINconfPath);
        JsonSerializerOptions @options = new()
        {
            WriteIndented = true
        };
        File.WriteAllText(MAINconfPath, JsonSerializer.Serialize<ConfigFile>(tempconf, @options));
        return tempREG;
    }

    public static void WriteToConfig(ConfigFile conf, string StreamerName)
    {
        if (StreamerName.StartsWith("{new}"))
        {
            if (!Path.Exists(Path.Join(subConfDir, StreamerName.Split("{new}")[1], "config.json")))
            {Directory.CreateDirectory(Path.Join(subConfDir, StreamerName.Split("{new}")[1]));
            StreamWriter f = File.CreateText(Path.Join(subConfDir, StreamerName.Split("{new}")[1], "config.json"));}
            StreamerName = StreamerName.Split("{new}")[1];
            if (!PathRegister.ContainsKey(StreamerName)) PathRegister.Add(StreamerName, Path.Join(subConfDir, StreamerName, "config.json"));
        }
        JsonSerializerOptions options = new()
        {
            WriteIndented = true
        };
        string ConfigJson = JsonSerializer.Serialize(conf, options);
        File.WriteAllText(PathRegister[StreamerName], ConfigJson);
    }
    public static ConfigFile config(string StreamerName)
    {
        string confPath = PathRegister[StreamerName];
        ConfigFile conf = new ConfigFile
        {
            token = "[Your BotAccount token here]",
            username = "[The name of the botaccount]",
            ytPlaylist = "[The Id of the YT playlist u want Songs to be transported too]",
            StreamerName = "[The Streamer name the bot should be serving. All lowercase]",
            discordToken = "[The discord bots Tokens]",
            maxSongs = -1,
            streamerID = 11111111111111111111,
            TWITCHAPICLIENTKEY = "fb"
        };
        if (!File.Exists(confPath))
        {   
            ConfigGenerator.ConfigCLI();
            return conf;
        } else
        {
            string configFileContent = File.ReadAllText(confPath);
            ConfigFile tempconf = JsonSerializer.Deserialize<ConfigFile>(configFileContent);
            if (tempconf == null) 
            { File.Move(confPath, Path.Join(confPath,"invalid_Review.json"));Console.WriteLine($"-------------ERROR WITH CONFIG AT: {confPath}-------------"); Console.ReadLine(); }
            else if (tempconf.streamerID == 11111111111111111111 || tempconf.token.Contains("[") || tempconf.username.Contains("[") || tempconf.ytPlaylist.Contains("[") || tempconf.StreamerName.Contains("[") || tempconf.discordToken.Contains("[") )
            {
                ConfigGenerator.ConfigCLI();
            } 
            else {
                conf = tempconf;
                return conf;
            }
            
        }
        return conf;
    }
}

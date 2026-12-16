
using System.Dynamic;
using System.Security.AccessControl;

namespace SongRequestBot
{
[System.Runtime.Versioning.UnsupportedOSPlatform("android")]
[System.Runtime.Versioning.UnsupportedOSPlatform("browser")]
public class Program()
{
    public static bool DevMode = false;
    public static bool DevMode2 = false;
    public static bool SubVipMode = false;
    public static bool QueueEmpty = false;
    public static Dictionary<string, bool> DiscordActive = new() {
        {"", true}
    };
    public static List<string> premiumUsers = ["carlimero12"];
    public static int HowManyOfAKind = 100;
    public static List<string> authUsers = ["2_clover", "n1ghtthef0x", "jorgenthehorg"];
    public static string YTProfileName = "user1234"; 

    static async Task Main()
    {
        Console.WriteLine("Start");
        DevMode = File.Exists("debug");
        DevMode2 = File.Exists("debug2");
        if (!File.Exists("client_secrets.json"))
        {
            throw new Exception("Google API secrets missing. Refer to setup guide");    
        }
        if (!File.Exists("config.json"))
        {
            ConfigGenerator.ConfigCLI();
            return;
        }
        if (TLIBSecrets.config("main").discordToken != "null" && File.Exists("config.json"))
        {    
            try {TLIBSecrets.DiscordRegister.Add(TLIBSecrets.config("main").streamerID, TLIBSecrets.config("main").StreamerName);}
            catch(Exception e) {Console.WriteLine(e);}
            DiscordClientApi.DiscordClientInitializer();
        }

        if (TLIBSecrets.config("main").token != "null" && File.Exists("config.json"))
        {
            TLIBSecrets.Streamers.Add(TLIBSecrets.config("main").StreamerName);
            TwitchClientAPI.StaticMethod();
            foreach (string streamer in TLIBSecrets.Streamers)
            {
                DiscordActive.Add(streamer, true);
            }
        }
        await SR_Reward.StartAsync();

        await Task.Delay (Timeout.Infinite);
    }
}
}
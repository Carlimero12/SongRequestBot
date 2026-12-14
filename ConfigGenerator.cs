using System;
using System.Text.RegularExpressions;
using NetCord.JsonConverters;
namespace SongRequestBot;

public class ConfigGenerator
{

    public static string Input(string textQuestion)
    {
        Console.Clear();
        Console.WriteLine(textQuestion);
        string ?line = Console.ReadLine();
        if (line != null)
        {
            return line;
        }
        else
        {
            Console.Clear();
            Console.WriteLine("There has been a Error with the Setup. Please restart the Application");
            Console.ReadLine();
            throw new Exception("Input cant be null");
        }
    }
    public static void ConfigCLI()
    {
        ConfigFile Configuration = new ConfigFile
        {
            StreamerName = "fb",
            username = "fb",
            ytPlaylist = "fb",
            maxSongs = -1,
            token = "fb",
            discordToken = "fb",
            streamerID = 0,
            TWITCHAPICLIENTKEY="fb"
        };
        // The config tool


        string inputS;
        inputS = Input("Please enter ur Twitch.tv name here: ");
        Configuration.StreamerName = inputS.ToLower();
        
        //Get maxplaylis
        inputS = Input("Max amount of playlist lenght? (Press Enter for no limit.): ");
        if(!int.TryParse(inputS, out int result) || int.IsNegative(result) || result == 0)
        {
            if (string.IsNullOrWhiteSpace(inputS))
            {
                
            }
            else throw new Exception("Input has to be a number.");
        }
        Configuration.maxSongs = result;

        inputS = Input("Input the Youtube Playlist link: ");
        string Link = inputS;
        Regex YoutubeVideoIDRegex = new Regex(@"(?:youtu\.be\/|(?:[a-z]+\.)?youtube\.com\/)(?:.*list=)([a-zA-Z0-9\-_]+)", RegexOptions.IgnoreCase);
        Match youtubeMatchID = YoutubeVideoIDRegex.Match(Link);
        if (youtubeMatchID.Groups[1].Value.Count() != 13)
        {
            Console.Clear();
            Console.WriteLine("There has been a Error with the Setup. Please restart the Application");
            Console.ReadLine();
            Environment.Exit(123);
        }
        Console.WriteLine(youtubeMatchID.Groups[1].Value);
        Configuration.ytPlaylist = youtubeMatchID.Groups[1].Value;

        inputS = Input("Enter the exact Username for ur Twitch Bot account.: ");
        Configuration.username = inputS.ToLower();

        inputS = Input("Enter the Discord bot Token (name this null to disable Discord side): ");
        Configuration.discordToken = inputS;

        inputS = Input("Enter the Twitch Bot token (name this null to disable twitch side): ");
        Configuration.token = inputS;
        TLIBSecrets.WriteToConfig(Configuration, "{new}"+Configuration.StreamerName);
        
        Console.Clear();
        Console.WriteLine("Setup is done"+ System.Environment.NewLine + "Now restart this app to  start Bot" + System.Environment.NewLine + "Press any Key to close...");
        Console.ReadLine();
        Environment.Exit(123);
        }
}

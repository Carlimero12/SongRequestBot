using System.Text.RegularExpressions;
using TwitchLib.Client;
using TwitchLib.Client.Events;
using TwitchLib.Client.Models;
using Google.Apis.YouTube.v3.Data;
using Microsoft.Extensions.Logging;
using TwitchLib.Api;
using System.Text.Json;
using TwitchLib.EventSub.Websockets;

namespace SongRequestBot;

public class TwitchClientAPI
{
    private static ILoggerFactory loggerFactory = LoggerFactory.Create(c => c
        .AddConsole()
        //.SetMinimumLevel(LogLevel.Trace) // uncomment to view raw messages received from twitch
    );
    private static ConnectionCredentials Twcredentials = new ConnectionCredentials(TLIBSecrets.config("main").username, TLIBSecrets.config("main").token);
    public static TwitchClient client = new TwitchClient(loggerFactory: loggerFactory)
    {
        ChatCommandIdentifiers = { "!", "?"},
    };
    public static Dictionary<string, List<string>> lastID = new()
    {
        { "def", [] }
    };
    public static Dictionary<string, List<string>> bannedUsers = new()
    {
        { "def", [] }
    };
    public static Dictionary<string, bool> songrequests = new()
    {
        { "def", true }
    };
    public static Dictionary<string, List<PlaylistItem>> VidIdList = new()
    {
        { "def", [] }
    };
    public TwitchClientAPI()
    {
    }

    public static async void StaticMethod()
    {
        foreach (string streamer in TLIBSecrets.Streamers)
        {
            songrequests.Add(streamer, true);
            VidIdList.Add(streamer, []);
            bannedUsers.Add(streamer, ["carlimero12"]);
            lastID.Add(streamer, []);
        }
        client.Initialize(Twcredentials);
        client.OnChatCommandReceived += Client_OnChatCommandReceived;
        client.OnConnected += Client_OnConnected;
        client.OnUserTimedout += Client_OnTimeoutReceived;
        client.OnMessageReceived += Client_OnMessageReceived;
        client.OnJoinedChannel += Client_OnJoinedChannel;
        await client.ConnectAsync();
    }

    static async Task Client_OnConnected(object? sender, OnConnectedEventArgs e)
    {
        foreach (string channel in TLIBSecrets.Streamers)
        if (!channel.Contains("ex") && !channel.Contains("def")) await client.JoinChannelAsync(channel);
    }

    static async Task Client_OnJoinedChannel(object? sender, OnJoinedChannelArgs e)
    {
        Console.WriteLine($"Connected to {e.Channel}");

        Console.WriteLine($"\nStarted as {e.BotUsername}. Youtube API linked. send Messages containing youtube links for any video and it will be added to the queue. Dont spam.");
        if (!Program.DevMode)
        {
            await client.SendMessageAsync(e.Channel, TLIBSecrets.config(e.Channel).StartupMSG);
        }
        await YTPlaylistManagment.CountPlaylist(e.Channel);
    }
    static TwitchAPI api = new TwitchAPI { Settings = { ClientId = TLIBSecrets.config("main").TWITCHAPICLIENTKEY, Secret =  TLIBSecrets.config("main").CLIENTSECRET} };
    static async Task Client_OnTimeoutReceived(object? sender, OnUserTimedoutArgs e)
    {
        if (!(e.UserTimeout.Username == TLIBSecrets.config(e.UserTimeout.Channel).username))
        {
            return;
        }
        int timeouttime = Int32.Parse(e.UserTimeout.TimeoutDuration.TotalMilliseconds.ToString());
        Console.WriteLine($"I have been Timeouted on {e.UserTimeout.Channel} for {timeouttime / 1000 }seconds");
        await Task.Delay(timeouttime + 500);
        await client.SendMessageAsync(e.UserTimeout.Channel, $"Timeout over; Ready again. DevMode: {Program.DevMode}");
    }

    static async Task Client_OnMessageReceived(object? sender, OnMessageReceivedArgs e)
    {
        string[] arguments = e.ChatMessage.Message.Split(" ");
        if (arguments[0].ToLower() != "!sr")
        {
            return;
        }
        if (TLIBSecrets.config(e.ChatMessage.Channel).accessToken != "fb" && TLIBSecrets.config(e.ChatMessage.Channel).CLIENTSECRET != "fb" && TLIBSecrets.config(e.ChatMessage.Channel).refreshToken != "fb")
        {
            await client.SendMessageAsync(e.ChatMessage.Channel, $"SR'S ARE REWARD ONLY ON THIS CHANNEL!");
            return;
        }
        if (Program.SubVipMode && !e.ChatMessage.UserDetail.IsVip && !e.ChatMessage.UserDetail.IsSubscriber && !e.ChatMessage.UserDetail.IsModerator && !e.ChatMessage.IsBroadcaster)
        {
            await client.SendMessageAsync(e.ChatMessage.Channel, $"@{e.ChatMessage.Username} Sub/Vip mode is active!");
            return;
        }
        Console.WriteLine($"{e.ChatMessage.Username}#{e.ChatMessage.Channel}: {e.ChatMessage.Message}");
        string Link = e.ChatMessage.Message;

        Regex YoutubeVideoIDRegex = new Regex(@"youtu(?:\.be|be\.com)/(?:.*v(?:/|=)|(?:.*/)?)([a-zA-Z0-9-_]+)", RegexOptions.IgnoreCase);
        Match youtubeMatchID = YoutubeVideoIDRegex.Match(Link);

        string MATCHID = youtubeMatchID.Groups[1].Value;
        if (MATCHID.Length != 11)
        {
            await client.SendMessageAsync(e.ChatMessage.Channel, $"@{e.ChatMessage.Username} Invalid Link");
            return;
        }
        Console.Write($"ResultOfRegex :{MATCHID}\n");
        if (songrequests[e.ChatMessage.Channel])
        {
            if (bannedUsers[e.ChatMessage.Channel].Contains(e.ChatMessage.Username))
            {
                await client.SendMessageAsync(e.ChatMessage.Channel, $"@{e.ChatMessage.Username} You have been banned from song requests!");
                return;
            }
            if (lastID[e.ChatMessage.Channel].Contains(MATCHID) && !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
            {
                if (lastID[e.ChatMessage.Channel].Count() >= Program.HowManyOfAKind)
                {
                    lastID[e.ChatMessage.Channel].Clear();
                }
                await client.SendMessageAsync(e.ChatMessage.Channel, $"Songrequest already requested!");
                return;
            }
            lastID[e.ChatMessage.Channel].Add(MATCHID);
            int IdListLenght = VidIdList.Count;
            if (IdListLenght >= TLIBSecrets.config(e.ChatMessage.Channel).maxSongs && TLIBSecrets.config(e.ChatMessage.Channel).maxSongs != -1)
            {
                await YTPlaylistManagment.RemoveFromPlaylist(item: VidIdList[e.ChatMessage.Channel].ElementAt(0), StreamerName:e.ChatMessage.Channel);
            }
            string name = await YTPlaylistManagment.AddToPlaylist(youtubeMatchID.Groups[1].Value, e.ChatMessage.Channel);
            Console.WriteLine(name);
            await client.SendMessageAsync(e.ChatMessage.Channel, $"Added {name} to queue!");
            string LogContext = $"{name} added by {e.ChatMessage.Username} at {DateTime.Now}";
            File.AppendAllText(Path.Join(Path.GetDirectoryName(TLIBSecrets.PathRegister[e.ChatMessage.Channel]), "requestlogs.txt"),
            LogContext + System.Environment.NewLine + System.Environment.NewLine);
        } else if (songrequests[e.ChatMessage.Channel]==false)
        {
            await client.SendMessageAsync(e.ChatMessage.Channel, $"Songrequests aren't Open!");
        } else
        {
            await client.SendMessageAsync(e.ChatMessage.Channel, $"Something Went Wrong!");
            return;
        }
    }
    static async Task Client_OnChatCommandReceived(object? sender, OnChatCommandReceivedArgs e)
    {
        var channel = e.ChatMessage.Channel;
        var command = e.Command;
        Console.WriteLine($"Catched command: {command}# in {channel}");
        switch (command.Name.ToLower())
        {
            // [Obsolete("This is a old uncompliant implementation of srname. use a 30d cash from orig yt api with custom search engine for future cashe.")]
            // case "srname":
            //     if (string.IsNullOrWhiteSpace(command.ArgumentsAsString))
            //     {
            //         await client.SendMessageAsync(e.ChatMessage.Channel, "You have to include the Song search query.");
            //         break;
            //     }
            //     var results = await Program.youtubeEXCLI.Search.GetVideosAsync(command.ArgumentsAsString).CollectAsync(1);
            //     if (results.Count() < 1)
            //     {
            //         await client.SendMessageAsync(e.ChatMessage.Channel, "No result was found.");
            //         break; 
            //     }
            //     var video = results[0];
            //     string name1 = await YTPlaylistManagment.AddToPlaylist(video.Id.Value, e.ChatMessage.Channel); 
            //     Console.WriteLine($"{video.Id.Value} -> {video.Title} # {video.Author}");
            //     await client.SendMessageAsync(e.ChatMessage.Channel, $"Added {video.Title} by {video.Author} to queue.");
            //     break;
            case "srgamba": //Once implemented randomice using cashe list
                if (TLIBSecrets.config(channel).accessToken != "fb")
                {
                    Console.WriteLine($"SR'S ARE REWARD ONLY ON THIS CHANNEL!");
                    return;
                }
                string name = await YTPlaylistManagment.AddToPlaylist(
                    TLIBSecrets.config(StreamerName:e.ChatMessage.Channel).SR_Random_IDS
                    .ElementAt(Random.Shared.Next(0, TLIBSecrets.config(StreamerName:e.ChatMessage.Channel)
                    .SR_Random_IDS.Count())), StreamerName: e.ChatMessage.Channel);
                await client.SendMessageAsync(e.ChatMessage.Channel, $"Added {name} to queue!");
                break;
            case "shutdown":
                if (!Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                {
                    return;
                }
                await client.SendMessageAsync(channel, $"@{e.ChatMessage.Username} ShuttingDown");
                await Task.Delay(500);
                Environment.Exit(123456789);
                throw new Exception("shutdown rand successfully");
            case "sr":
                break;
            case "submode":
                if (!e.ChatMessage.UserDetail.IsModerator && !e.ChatMessage.IsBroadcaster && !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                {
                    await client.SendMessageAsync(channel, $"@{e.ChatMessage.Username} You dont have Permission to perform this action. See all commands at !help");
                    return;
                }
                Program.SubVipMode = !Program.SubVipMode;
                await client.SendMessageAsync(channel, $"""@{e.ChatMessage.Username} Toggled SubOnly mode. State of var: {Program.SubVipMode}""");
                break;
            case "srdc":
                if (!e.ChatMessage.UserDetail.IsModerator && !e.ChatMessage.IsBroadcaster && !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                {
                    await client.SendMessageAsync(channel, $"@{e.ChatMessage.Username} You dont have Permission to perform this action. See all commands at !help");
                    return;
                }
                Program.DiscordActive[e.ChatMessage.Channel.ToLower()] = !Program.DiscordActive[e.ChatMessage.Channel.ToLower()];
                await client.SendMessageAsync(channel, $"""@{e.ChatMessage.Username} Toggled Discord SR's. state {Program.DiscordActive[e.ChatMessage.Channel.ToLower()]}""");
                break;
            case "redoreward":
                if (!Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                {
                    return;
                }
                await SR_Reward.redoReward(e.ChatMessage.Channel);
                break;
                
            case "tokenrefresh":
                if (!Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                {
                    return;
                }
                if (TLIBSecrets.config(channel).accessToken != "fb")
                {
                    await client.SendMessageAsync(channel, $"""@{e.ChatMessage.Username} Refreshing token""");
                    await SR_Reward.ResetToken(e.ChatMessage.Channel.ToLower());
                }
                break;
            case "resetplaylist":
                if (!e.ChatMessage.IsBroadcaster && !e.ChatMessage.UserDetail.IsModerator && !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()) || Program.QueueEmpty || VidIdList.Count() < 2)
                {
                    await client.SendMessageAsync(channel, $"@{e.ChatMessage.Username} You dont have Permission to do this or the Queue is alr empty");
                    return;
                }
                if (command.ArgumentsAsList.Count() == 0)
                {
                    await client.SendMessageAsync(channel, $"""@{e.ChatMessage.Username} Type "!clearqueue confirm" to delete all songs in Queue""");
                    return;
                } else if (command.ArgumentsAsList[0].ToString().ToLower() == "confirm")
                {
                    Console.WriteLine(TLIBSecrets.config(channel).ytPlaylist);

                    await YTPlaylistManagment.youTubeService.Playlists.Delete(TLIBSecrets.config(channel).ytPlaylist).ExecuteAsync();
                    Playlist newPlaylist = new Playlist();
                    newPlaylist.Snippet = new PlaylistSnippet();
                    newPlaylist.Snippet.Title = $"{TLIBSecrets.config(channel).StreamerName}'s Playlist";
                    newPlaylist.Snippet.Description = $"The Songrequest Playlist for {TLIBSecrets.config(channel).StreamerName}";
                    newPlaylist.Status = new PlaylistStatus();
                    newPlaylist.Status.PrivacyStatus = TLIBSecrets.config(channel).YTPlaylist_PrivacyStatus;
                    newPlaylist = await YTPlaylistManagment.youTubeService.Playlists.Insert(newPlaylist, "snippet,status").ExecuteAsync();

                    ConfigFile confs = TLIBSecrets.config(channel);
                    confs.ytPlaylist = newPlaylist.Id;
                    TLIBSecrets.WriteToConfig(conf:confs, e.ChatMessage.Channel);
                    await Task.Delay(5000);
                    await client.SendMessageAsync(channel, $"Successfully reset Playlist. New Playlist at: https://www.youtube.com/playlist?list={newPlaylist.Id}");
                } else return;
                break;
            case "songrequests":
                if (!e.ChatMessage.IsBroadcaster && !e.ChatMessage.UserDetail.IsModerator && !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                {
                    await client.SendMessageAsync(channel, "Only Streamer and Mods can toggle SongRequests!");
                    return;
                }
                string responseMSG = "Off";
                if (songrequests[channel]) { songrequests[channel] = false; responseMSG = "are closed now!"; }
                else  { songrequests[channel] = true; responseMSG = "are open now! Use !sr [youtubeLink] to add to the queue."; }
                await client.SendMessageAsync(channel, "SongRequests " + responseMSG);
                break;
            case "playlist":
                await client.SendMessageAsync(channel, $"Playlist at: https://www.youtube.com/playlist?list={TLIBSecrets.config(channel).ytPlaylist}");
                break;
            case "help":
                if (command.ArgumentsAsList.Count is 0)
                {
                    var helpText = "Available commands: !help [command], !playlist, !sr [youtube video link], !srname [Youtube Video Title]";
                    if ((e.ChatMessage.IsBroadcaster || e.ChatMessage.UserDetail.IsModerator) && !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                    {
                        helpText += ", !songrequests";
                        helpText += ", !resetplaylist";
                        helpText += ", !subMode";
                    }
                    if (Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                    {
                        helpText += ", !songrequests";
                        helpText += ", !resetplaylist";
                        helpText += ", !subMode";
                        helpText += ", !shutdown";
                    }
                    await client.SendMessageAsync(channel, helpText);
                    return;
                }
                switch (command.ArgumentsAsList[0])
                {
                    case "clearqueue":
                        if (!e.ChatMessage.IsBroadcaster || !e.ChatMessage.UserDetail.IsModerator || !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                        {
                            await client.SendMessageAsync(channel, "You dont have Permission for this Command");
                            return;
                        }
                        await client.SendMessageAsync(channel, "The !clearqueue command clears the Youtube Playlist");
                        break;
                    case "songrequests":
                        if (!e.ChatMessage.IsBroadcaster || !e.ChatMessage.UserDetail.IsModerator || !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                        {
                            await client.SendMessageAsync(channel, "You dont have Permission for this Command");
                            return;
                        }
                        await client.SendMessageAsync(channel, "The !songrequests command toggles SongRequests open / closed.");
                        break;
                    case "shutdown":
                        if (!Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                        {
                            await client.SendMessageAsync(channel, "You dont have Permission for this Command");
                            return;
                        }
                        await client.SendMessageAsync(channel, "The !shutdown command shuts the SR network down. MAIN trust accs only.");
                        break;
                    case "playlist":
                        await client.SendMessageAsync(channel, "The !playlist command shows the link to the current queue.");
                        break;
                    case "help":
                        await client.SendMessageAsync(channel, "The !help command provides information about available commands.");
                        break;
                    case "submode":
                        if (!e.ChatMessage.IsBroadcaster || !e.ChatMessage.UserDetail.IsModerator || !Program.authUsers.Contains(e.ChatMessage.Username.ToLower()))
                        {
                            await client.SendMessageAsync(channel, "You dont have Permission for this Command");
                            return;
                        }
                        await client.SendMessageAsync(channel, "The !submode command turns the sr's to sub and vip only mode.");
                        break;
                    default:
                        await client.SendMessageAsync(channel, $"No help available for command: {command.ArgumentsAsList[0]}");
                        break;
                }
                break;
            default:
                Console.WriteLine($"Unknown command: {command.Name}");
                break;
        }
}

}

using NetCord;
using NetCord.Services;
using NetCord.Services.ApplicationCommands;
using NetCord.Rest;
using NetCord.Gateway;
using Google.Apis.YouTube.v3.Data;


namespace SongRequestBot;
public enum SongRequestState
{
    Close,
    Check,
    [SlashCommandChoice(Name = "Open")]
    Open,
}
public class ExampleModule : ApplicationCommandModule<ApplicationCommandContext>
{

    [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    [SlashCommand("sr", "Adds a song with link to the Queue!",
        DefaultGuildPermissions = Permissions.SendMessages,
        Contexts = [InteractionContextType.Guild])]
    public async Task SR([SlashCommandParameter(Name = "link", Description = "The Link to the YT Vid")] string @link)
    {
        if (Context == null)
        {
            return;
        }
        await Context.Interaction.SendResponseAsync(
            InteractionCallback.DeferredMessage()
        );
        if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
        await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
            return;
        }
        if (Context.Channel.Id != TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).CommandChannel)
        {
            await Context.Interaction.DeleteResponseAsync();
            MessageProperties msg1 = new() {Content = $"Server: {Context.Guild.Name}\nPlease only use Songrequestbot in the defined Channel (<#{Context.Channel.Id}>)"};
            await Context.User.GetDMChannelAsync().Result.SendMessageAsync(msg1);
            return;
        }
        User user = Context.User;
        ulong ChannelId = Context.Channel.Id;
        Guild guid = Context.Guild;
        if (link == null)
        {
            await Context.Interaction.ModifyResponseAsync(message =>
                message.Content = "The Link Parameter must not be Null"
            );
            return;
        }
        Task<string> s = Task.Run(async () => await DiscordClientApi.AddSong_Command(link, user, guild:guid, ChannelId));
        await Context.Interaction.ModifyResponseAsync(message =>
            message.Content = s.Result
        );
        return;
    }

    // [Obsolete("This is a old uncompliant implementation of srname. use a 30d cash from orig yt api with custom search engine for future cashe.")]
    // [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    // [SlashCommand("srname", "Adds a song with Name to the Queue!",
    //     DefaultGuildPermissions = Permissions.SendMessages,
    //     Contexts = [InteractionContextType.Guild])]
    // public async Task srname([SlashCommandParameter(Name = "songname", Description = "The Name of the YT Vid (maybe with artist name)")] string @link)
    // {
    //     if (Context == null)
    //     {
    //         return;
    //     }
    //     await Context.Interaction.SendResponseAsync(
    //         InteractionCallback.DeferredMessage()
    //     );
    //     if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
    //     await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
    //         return;
    //     }

    //     User user = Context.User;
    //     ulong ChannelId = Context.Channel.Id;
    //     if (string.IsNullOrWhiteSpace(link))
    //     {
    //         await Context.Interaction.ModifyResponseAsync(message =>
    //             message.Content = "The Name Parameter must not be Empty"
    //         );
    //         return;
    //     }
    //     var results = await Program.youtubeEXCLI.Search.GetVideosAsync(link).CollectAsync(1);
    //     var video = results[0];
    //     if (results.Count() < 1)
    //     {
    //         await Context.Interaction.ModifyResponseAsync(message =>
    //             message.Content = $"No results."
    //         );
    //         return;
    //     }
    //     string name1 = await YTPlaylistManagment.AddToPlaylist(video.Id.Value, StreamerName: TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]);
    //     Console.WriteLine($"{video.Id.Value} -> {video.Title} # {video.Author}");
    //     await Context.Interaction.ModifyResponseAsync(message =>
    //         message.Content = $"Added {video.Title} by {video.Author} to queue."
    //     );
    //     return;
    // }

    [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    [SlashCommand("requeststatus", "Sets the Requests to open or Closed",
        DefaultGuildPermissions = Permissions.Administrator,
        Contexts = [InteractionContextType.Guild])]
    public async Task toggleRequests(SongRequestState state = SongRequestState.Check)
    {
        if (Context == null || Context.Guild == null)
        {
            return;
        }
        await Context.Interaction.SendResponseAsync(
            InteractionCallback.DeferredMessage()
        );
        if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
        await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
            return;
        }
        if (Context.Channel.Id != TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).CommandChannel)
        {
            await Context.Interaction.DeleteResponseAsync();
            MessageProperties msg = new() {Content = $"Server: {Context.Guild.Name}\nPlease only use Songrequestbot in the defined Channel (<#{Context.Channel.Id}>)"};
            await Context.User.GetDMChannelAsync().Result.SendMessageAsync(msg);
            return;
        }
        if (state.ToString() == "Close")
        {
            TwitchClientAPI.songrequests[TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]] = false;
            await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Closed Requests");
        } else if (state.ToString() == "Open")
        {
            TwitchClientAPI.songrequests[TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]] = true;
            await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Opened Requests");
        } else
        {
            await Context.Interaction.ModifyResponseAsync(message=>  message.Content = $"SongRequests are {TwitchClientAPI.songrequests}".Replace("True", "opened").Replace("False","closed"));
        }
    }

    [RequireContext<ApplicationCommandContext>(RequiredContext.DM)]
    [SlashCommand("whitelistguild", "Whitelists a Guild", Contexts = [InteractionContextType.BotDMChannel])]
    public string WhitelistGuild(string GuildIdStr)
    {
        ulong GuildId = ulong.Parse(GuildIdStr);
        if (Context.User.Id != 1201127619299655741)
        {
            return "No permission to do this";
        }
        DiscordClientApi.GuildWhitelist.Add(GuildId);
        return $"Added {GuildId} to whitelist";
    }

    [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    [SlashCommand("listsongs", "Gives a list of all current Songs in queue with links to them.", Contexts = [InteractionContextType.Guild])]
    public async Task ListSongs()
    {
        if (Context == null || Context.Guild == null)
        {
            return;
        }

        await Context.Interaction.SendResponseAsync(
            InteractionCallback.DeferredMessage()
        );
        if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
        await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
            return;
        }
        if (Context.Channel.Id != TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).CommandChannel)
        {
            await Context.Interaction.DeleteResponseAsync();
            MessageProperties msg1 = new() {Content = $"Server: {Context.Guild.Name}\nPlease only use Songrequestbot in the defined Channel (<#{Context.Channel.Id}>)"};
            await Context.User.GetDMChannelAsync().Result.SendMessageAsync(msg1);
            return;
        }
        string songlist = "";
        foreach(PlaylistItem item in TwitchClientAPI.VidIdList[TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]])
        {
            songlist += $"{item.Snippet.Title} -- https://youtube.com/watch?v={item.Id}\n";
        }
        MessageProperties msg = new()
        {
            Content = $"All Songs: {songlist[..1700]}\n-Cutoff"
        };
        if (Program.premiumUsers.Contains(Context.User.Username.ToLower()))
        {
            using (FileStream stream = File.Open("songlist.txt", FileMode.Open))
            {
                await File.WriteAllTextAsync("songlist.txt", songlist);
                msg = new()
                {
                    Attachments = [new AttachmentProperties(fileName: "songlist.txt", File.OpenRead("songlist.txt"))],
                    Content = "A List of all files"
                };
            }
        }
        await Context.Channel.SendMessageAsync(msg);
    }

    [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    [SlashCommand("playlist", "Retrieve playlistLink.", Contexts = [InteractionContextType.Guild])]
    public async Task playlist()
    {
        if (Context == null || Context.Guild == null)
        {
            return;
        }
        await Context.Interaction.SendResponseAsync(
            InteractionCallback.DeferredMessage()
        );
        if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
        await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
            return;
        }
        if (Context.Channel.Id != TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).CommandChannel)
        {
            await Context.Interaction.DeleteResponseAsync();
            MessageProperties msg1 = new() {Content = $"Server: {Context.Guild.Name}\nPlease only use Songrequestbot in the defined Channel (<#{Context.Channel.Id}>)"};
            await Context.User.GetDMChannelAsync().Result.SendMessageAsync(msg1);
            return;
        }
        await Context.Interaction.ModifyResponseAsync(message =>
            message.Content = $"Playlist at: https://www.youtube.com/playlist?list={TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).ytPlaylist}"
        );
    }

    [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    [SlashCommand("resetplaylist", "Deletes and recreates the youtubePlaylist linked to yt api!",
        DefaultGuildPermissions = Permissions.Administrator,
        Contexts = [InteractionContextType.Guild])]
    public async Task resetplaylist()
    {
        if (Context == null || Context.Guild == null)
        {
            return;
        }
        await Context.Interaction.SendResponseAsync(
            InteractionCallback.DeferredMessage()
        );
        if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
        await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
            return;
        }
        if (Context.Channel.Id != TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).CommandChannel)
        {
            await Context.Interaction.DeleteResponseAsync();
            MessageProperties msg1 = new() {Content = $"Server: {Context.Guild.Name}\nPlease only use Songrequestbot in the defined Channel (<#{Context.Channel.Id}>)"};
            await Context.User.GetDMChannelAsync().Result.SendMessageAsync(msg1);
            return;
        }
        Console.WriteLine(TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).ytPlaylist);

        await YTPlaylistManagment.youTubeService.Playlists.Delete(TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).ytPlaylist).ExecuteAsync();
        Playlist newPlaylist = new Playlist();
        newPlaylist.Snippet = new PlaylistSnippet();
        newPlaylist.Snippet.Title = $"{TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).StreamerName}'s Playlist";
        newPlaylist.Snippet.Description = $"The Songrequest Playlist for {TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).StreamerName}";
        newPlaylist.Status = new PlaylistStatus();
        newPlaylist.Status.PrivacyStatus = TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).YTPlaylist_PrivacyStatus;
        newPlaylist = await YTPlaylistManagment.youTubeService.Playlists.Insert(newPlaylist, "snippet,status").ExecuteAsync();

        ConfigFile confs = TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]);
        confs.ytPlaylist = newPlaylist.Id;
        TLIBSecrets.WriteToConfig(conf:confs, TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]);
        List<string> ids = ["U7XuSQwUH2Y"];
        List<PlaylistItem>Vidlist=TwitchClientAPI.VidIdList[TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]];
        foreach (PlaylistItem item in Vidlist)
        {
            if (Random.Shared.Next(0, 100) < 90)
            {
                Vidlist.Remove(item);
            }
        }
        foreach (PlaylistItem i in Vidlist)
        {
            await YTPlaylistManagment.AddToPlaylist(i.Id, TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]);
        }
        await YTPlaylistManagment.CountPlaylist(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]);
        await Task.Delay(5000);
        await Context.Interaction.ModifyResponseAsync(message =>
            message.Content = $"Successfully reset Playlist. New Playlist at: https://www.youtube.com/playlist?list={newPlaylist.Id}"
        );
    }

    [RequireContext<ApplicationCommandContext>(RequiredContext.Guild)]
    [SlashCommand("auth", "Retrieve playlistLink.", Contexts = [InteractionContextType.Guild])]
    public async Task auth()
    {
        if (Context == null || Context.Guild == null)
        {
            return;
        }
        await Context.Interaction.SendResponseAsync(
            InteractionCallback.DeferredMessage()
        );
        if (!TLIBSecrets.DiscordRegister.ContainsKey(Context.Guild.OwnerId)) {
        await Context.Interaction.ModifyResponseAsync(message=>  message.Content = "Not recognized server. Consider updating Configuration if you are Self hosting,\nOr contact your Provider.");
            return;
        }
        if (Context.Channel.Id != TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).CommandChannel)
        {
            await Context.Interaction.DeleteResponseAsync();
            MessageProperties msg1 = new() {Content = $"Server: {Context.Guild.Name}\nPlease only use Songrequestbot in the defined Channel (<#{Context.Channel.Id}>)"};
            await Context.User.GetDMChannelAsync().Result.SendMessageAsync(msg1);
            return;
        }

        await Context.Interaction.ModifyResponseAsync(message =>
            message.Content = $"Playlist at: https://www.youtube.com/playlist?list={TLIBSecrets.config(TLIBSecrets.DiscordRegister[Context.Guild.OwnerId]).ytPlaylist}"
        );
    }
}

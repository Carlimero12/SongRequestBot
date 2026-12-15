using System.Linq.Expressions;
using System.Net.Http.Json;
using System.Net.Security;
using System.Text.Json;
using System.Text.RegularExpressions;
using Google.Apis.Http;
using TwitchLib.Api;
using TwitchLib.Api.Auth;
using TwitchLib.Api.Core.Enums;
using TwitchLib.Api.Core.Exceptions;
using TwitchLib.Api.Helix.Models.Polls;
using TwitchLib.EventSub.Core.EventArgs.Channel;
using TwitchLib.EventSub.Websockets;
using TwitchLib.EventSub.Websockets.Core.EventArgs;
namespace SongRequestBot;

public class DeviceReturnReq
{
    public required string device_code { get; set; }
    public required int expires_in { get; set; }
    public required int interval {get; set;}
    public required string user_code {get; set;}
    public required string verification_uri {get;set;}
}

public class DeviceSecondReturn
{
    public required string access_token { get; set; }
    public required int expires_in { get; set; }
    public required string refresh_token {get; set;}
    public required string[] scope {get; set;}
    public required string token_type {get;set;}
}
public class SR_Reward
{
    public static Dictionary<string, EventSubWebsocketClient> eventSub = new();

    static TwitchAPI api = new TwitchAPI { Settings = { ClientId = TLIBSecrets.config("main").TWITCHAPICLIENTKEY, Secret = TLIBSecrets.config("main").CLIENTSECRET } };
    public static async Task StartAsync()
    {
        foreach (string streamer in TLIBSecrets.Streamers)
        {
            if (TLIBSecrets.config(streamer).accessToken == "fb" || TLIBSecrets.config(streamer).StreamerNumericID == "fb" || TLIBSecrets.config(streamer).refreshToken =="fb")
            {continue;}
            if ((api.Auth.ValidateAccessTokenAsync(TLIBSecrets.config(streamer).accessToken) == null))
            {
                [updarehere]
            }
            eventSub.Add(streamer, new EventSubWebsocketClient());
            eventSub[streamer].WebsocketConnected += async (_, e) =>
            {
                if (e.IsRequestedReconnect) return;
                Console.WriteLine($"Connected to {streamer}");
                await api.Helix.EventSub.CreateEventSubSubscriptionAsync(
                    type: "channel.channel_points_custom_reward_redemption.add",
                    version: "1",
                    condition: new Dictionary<string, string> { ["broadcaster_user_id"] = TLIBSecrets.config(streamer).StreamerNumericID },
                    method: EventSubTransportMethod.Websocket,
                    websocketSessionId: eventSub[streamer].SessionId,
                    accessToken: TLIBSecrets.config(streamer).accessToken
                );   
                eventSub[streamer].ChannelPointsCustomRewardRedemptionAdd += EventSub_OnRewardRedeemed;
            };

            await eventSub[streamer].ConnectAsync();
        }
    }

    static async Task OnConnect(object? sender, WebsocketConnectedArgs e)
    {
        
    }

    static async Task cancelReward(ChannelPointsCustomRewardRedemptionArgs e, string StreamerName)
    {
        var ev = e.Payload.Event;
        await api.Helix.ChannelPoints.UpdateRedemptionStatusAsync(
            broadcasterId: ev.BroadcasterUserId,
            rewardId: ev.Reward.Id,
            redemptionIds: [ev.Id],
            request: new TwitchLib.Api.Helix.Models.ChannelPoints.UpdateCustomRewardRedemptionStatus.UpdateCustomRewardRedemptionStatusRequest
            {
                Status = CustomRewardRedemptionStatus.CANCELED
            },
            accessToken: TLIBSecrets.config(StreamerName).accessToken
        );
    }

    static async Task acceptReward(ChannelPointsCustomRewardRedemptionArgs e, string StreamerName)
    {
        var ev = e.Payload.Event;
        await api.Helix.ChannelPoints.UpdateRedemptionStatusAsync(
            broadcasterId: ev.BroadcasterUserId,
            rewardId: ev.Reward.Id,
            redemptionIds: [ev.Id],
            request: new TwitchLib.Api.Helix.Models.ChannelPoints.UpdateCustomRewardRedemptionStatus.UpdateCustomRewardRedemptionStatusRequest
            {
                Status = CustomRewardRedemptionStatus.FULFILLED
            },
            accessToken: TLIBSecrets.config(StreamerName).accessToken
        );
    }

    static async Task EventSub_OnRewardRedeemed(object? sender, ChannelPointsCustomRewardRedemptionArgs e)
    {
        var ev = e.Payload.Event;

        string rewardName = ev.Reward.Title;
        string userText = ev.UserInput;
        string username = ev.UserName;
        string StreamerName = ev.BroadcasterUserName.ToLower();
        string StreamerID =ev.BroadcasterUserId;
        Console.WriteLine($"{username} redeemed {rewardName}: {ev.Reward.Id} #{ev.BroadcasterUserName}");
        if (rewardName != "SongRequest")
        {return;}

        if (TLIBSecrets.config(StreamerName).accessToken != "fb" && TLIBSecrets.config(StreamerName).CLIENTSECRET != "fb" && TLIBSecrets.config(StreamerName).refreshToken!="fb")
        {
            Console.WriteLine("SR_Reward Is responding;");
        }
        else
        {
            Console.WriteLine("Not enough creds.");
        }
        string Link = userText;

        Regex YoutubeVideoIDRegex = new Regex(@"youtu(?:\.be|be\.com)/(?:.*v(?:/|=)|(?:.*/)?)([a-zA-Z0-9-_]+)", RegexOptions.IgnoreCase);
        Match youtubeMatchID = YoutubeVideoIDRegex.Match(Link);

        string MATCHID = youtubeMatchID.Groups[1].Value;
        if (MATCHID.Length != 11)
        {
            await TwitchClientAPI.client.SendMessageAsync(StreamerName, $"@{username} Invalid Link");
            await cancelReward(e, StreamerID);
            return;
        }
        Console.Write($"ResultOfRegex :{MATCHID}\n");
        if (TwitchClientAPI.songrequests[StreamerName])
        {
            if (TwitchClientAPI.bannedUsers[StreamerName].Contains(username))
            {
                await TwitchClientAPI.client.SendMessageAsync(StreamerName, $"@{username} You have been banned from song requests!");
                await cancelReward(e, StreamerID);
                return;
                
            }
            if (TwitchClientAPI.lastID[StreamerName].Contains(MATCHID) && !Program.authUsers.Contains(username.ToLower()))
            {
                if (TwitchClientAPI.lastID[StreamerName].Count() >= Program.HowManyOfAKind)
                {
                    TwitchClientAPI.lastID[StreamerName].Clear();
                }
                await TwitchClientAPI.client.SendMessageAsync(StreamerName, $"Songrequest already requested!");
                await cancelReward(e, StreamerID);
                return;
            }
            TwitchClientAPI.lastID[StreamerName].Add(MATCHID);
            int IdListLenght = TwitchClientAPI.VidIdList.Count;
            if (IdListLenght >= TLIBSecrets.config(StreamerName).maxSongs && TLIBSecrets.config(StreamerName).maxSongs != -1)
            {
                await YTPlaylistManagment.RemoveFromPlaylist(item: TwitchClientAPI.VidIdList[StreamerName].ElementAt(0), StreamerName:StreamerName);
            }
            string name = await YTPlaylistManagment.AddToPlaylist(youtubeMatchID.Groups[1].Value, StreamerName);
            Console.WriteLine(name);
            await TwitchClientAPI.client.SendMessageAsync(StreamerName, $"Added {name} to queue!");
            string LogContext = $"{name} added by {username} at {DateTime.Now}";
            File.AppendAllText(Path.Join(Path.GetDirectoryName(TLIBSecrets.PathRegister[StreamerName]), "requestlogs.txt"),
            LogContext + System.Environment.NewLine + System.Environment.NewLine);
            await acceptReward(e, StreamerID);
        } else if (TwitchClientAPI.songrequests[StreamerName]==false)
        {
            await TwitchClientAPI.client.SendMessageAsync(StreamerName, $"Songrequests aren't Open!");
        } else
        {
            await TwitchClientAPI.client.SendMessageAsync(StreamerName, $"Something Went Wrong!");
        }
        
    }
    static HttpClient clientH = new HttpClient();
    public static async Task RefreshWatchDog()
    {
        await Task.Delay(1000);
        Console.WriteLine("Refresh Watchdog started, up\n");
        int refreshTime = 30*60*1000;
        while (true)
        {
            foreach(string StreamerName in TLIBSecrets.Streamers)
            {
                if (TLIBSecrets.config(StreamerName).accessToken == "fb" || TLIBSecrets.config(StreamerName).CLIENTSECRET == "fb" || TLIBSecrets.config(StreamerName).refreshToken == "fb")
                {
                    continue;
                }
                ConfigFile @new = TLIBSecrets.config(StreamerName);
                try
                {
                    if (!(await api.Auth.ValidateAccessTokenAsync(TLIBSecrets.config(StreamerName).accessToken) == null))
                    {
                        continue;
                    }                    
                    Console.WriteLine("TryAuth");
                    Dictionary<string, string> pollData3 = new Dictionary<string, string>
                    {
                        {"client_id", TLIBSecrets.config("main").TWITCHAPICLIENTKEY},
                        {"client_secret", TLIBSecrets.config("main").CLIENTSECRET},
                        {"grant_type", "refresh_token"},
                        {"refresh_token", TLIBSecrets.config(StreamerName).refreshToken}
                    };
                    HttpContent content3 = new FormUrlEncodedContent(pollData3);
                    HttpResponseMessage? response3 = await clientH.PostAsync("https://id.twitch.tv/oauth2/token", content3);
                    if (!response3.IsSuccessStatusCode)
                    {
                        Console.WriteLine(response3.StatusCode+ "\n " + (await response3.Content.ReadAsStringAsync()));
                        throw new BadRequestException("Incorrect return2");
                    }
                    DeviceSecondReturn? resp3 = await response3.Content.ReadFromJsonAsync<DeviceSecondReturn>();
                    if (resp3 == null)
                    {
                        throw new BadRequestException("Incorrect return");
                    }
                    @new.refreshToken = resp3.refresh_token;
                    @new.accessToken = resp3.access_token; 
                    Console.WriteLine("\n-----------\n" + StreamerName + "\nREF: " + resp3.refresh_token + "\nAUTH: " + resp3.access_token + "\n----NO1----\n");
                    TLIBSecrets.WriteToConfig(@new, StreamerName);
                }
                catch (BadRequestException rEx)
                { 
                    Console.WriteLine(rEx.Message);
                    Dictionary<string, string> product = new Dictionary<string, string>
                    {
                        {"client_id", TLIBSecrets.config(StreamerName).TWITCHAPICLIENTKEY},
                        {"scopes", "channel:manage:redemptions moderator:read:followers channel:bot"}
                    };
                    HttpContent content = new FormUrlEncodedContent(product);
                    HttpResponseMessage response = await clientH.PostAsync("https://id.twitch.tv/oauth2/device", content);
                    if (!response.IsSuccessStatusCode) {Console.WriteLine("AuthFail"); return;};
                    Console.WriteLine(await response.Content.ReadAsStringAsync());
                    DeviceReturnReq? mainret = await response.Content.ReadFromJsonAsync<DeviceReturnReq>();

                    if (mainret == null) return;

                    await DiscordClientApi.SendDM(TLIBSecrets.config(StreamerName).streamerID, $"{mainret.verification_uri}");
                    Dictionary<string, string> pollData = new Dictionary<string, string>
                    {
                        {"client_id", TLIBSecrets.config(StreamerName).TWITCHAPICLIENTKEY},
                        {"scopes", "channel:manage:redemptions moderator:read:followers channel:bot"},
                        {"device_code", mainret.device_code},
                        {"grant_type", "urn:ietf:params:oauth:grant-type:device_code"}  
                    };
                    HttpContent content2 = new FormUrlEncodedContent(pollData);
                    HttpResponseMessage? response2 = null;
                    while (DateTime.UtcNow < DateTime.UtcNow.AddSeconds(mainret.expires_in))
                    {
                        response2 = await clientH.PostAsync("https://id.twitch.tv/oauth2/token", content2);
                        if (response2.IsSuccessStatusCode)
                        {
                            break;
                        }
                        await Task.Delay(1200);
                    }
                    if (response2 != null && response2.IsSuccessStatusCode)
                    {
                        DeviceSecondReturn? resp = await response2.Content.ReadFromJsonAsync<DeviceSecondReturn>();
                        if (resp == null)
                        {
                            throw new Exception("Incorrect return");
                        }
                        @new.refreshToken = resp.refresh_token;
                        @new.accessToken = resp.access_token; 
                        Console.WriteLine("\n-----------\n" + StreamerName + "\nREF: " + @new.refreshToken + "\nAUTH: " + @new.accessToken + "\n-----------\n");
                        TLIBSecrets.WriteToConfig(@new, StreamerName);
                    }
                    if (DateTime.UtcNow >= DateTime.UtcNow.AddSeconds(mainret.expires_in) || response2 == null || !response2.IsSuccessStatusCode)
                    {
                        @new.refreshToken = "fb";
                        @new.accessToken = "fb"; 
                        Console.WriteLine("\n-----------\n" + StreamerName + "\nREF: " + @new.refreshToken + "\nAUTH: " + @new.accessToken + "\n-----------\n");
                        await DiscordClientApi.SendDM(TLIBSecrets.config(StreamerName).streamerID, $"Error. Set fallback, Commands authorized");                    
                    }
                }   
            }
            await Task.Delay(refreshTime);
        }
    } 

}

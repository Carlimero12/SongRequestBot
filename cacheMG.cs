using System;
using System.Xml;
using Google.Apis.Auth.OAuth2;
namespace SongRequestBot;

public class VidCacheObj
{
    public required string vidID {get;set;}
    public required string Title {get;set;}
    public required TimeSpan lenght {get;set;}
    public required DateTime ExpirationDate {get;set;}
}

public class VidCache()
{
    public required Dictionary<string, string> Title_to_ID {get;set;}
}

// public class cacheMG
// {
//     public static VidCache cacheINIT()
//     {
//         Dictionary<string, VidCache> @Title_to_cache = new() {};
//         if (File.Exists("cache.json"))
//         VidCache @ch = new()
//         {
//             Title_to_ID = @Title_to_ID
//         };
//         return @ch;
//     }

//     public static VidCache cache = cacheINIT();
//     public static async Task CacheWatcher()
//     {
        
//     }
// }
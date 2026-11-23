using System;
using System.Threading.Tasks;
using System.Web;
using ChainFX.Data;
using ChainFX.Web;

namespace ChainSee;

/// <summary>
/// To establish principal identity. 
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public class UserAuthenticateAttribute() : AuthenticateAttribute(true)
{
    const string WXAUTH = "wxauth";

    const int MAXAGE = 3600 * 6; // 6 hours


    public override bool Do(WebContext wc) => throw new NotImplementedException();

    public override async Task<bool> DoAsync(WebContext wc)
    {
        // try to restore principal from cookie token
        string user;
        if (wc.Cookies.TryGetValue(nameof(user), out user))
        {
            var o = WebUtility.ParseWebToken<User>(user);
            if (o != null)
            {
                wc.Principal = o;
                return true;
            }
        }

        if (!wc.IsWeChat) // not from weixin
        {
            // redirect to custom form authentication
            wc.GiveRedirect("/login?url=" + HttpUtility.UrlEncode(wc.Url));
            return false;
        }

        // wechat authenticate
        string openid;
        if (wc.Cookies.TryGetValue(nameof(openid), out openid)) // a previously kept openid
        {
            goto HasGotOpenId;
        }

        string state = wc.Query[nameof(state)];

      
        HasGotOpenId:

        // create principal
        await using var dc = Storage.NewDbContext();
        if (await dc.QueryTopAsync("SELECT * FROM user_vw WHERE im = $1", p => p.Set(openid)))
        {
            var prin = dc.ToObject<User>();
            wc.Principal = prin; // set principal
            wc.SetUserCookies(prin);
        }
        else // keep the acquired openid and signup
        {
            wc.SetCookie(nameof(openid), openid, MAXAGE);
            // new account
            wc.GiveRedirect("/signup?url=" + HttpUtility.UrlEncode(wc.Url));
            return false;
        }

        return true;
    }
}
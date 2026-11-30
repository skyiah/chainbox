using System;
using System.Threading.Tasks;
using System.Web;
using ChainFX.Web;

namespace ChainBox;

/// <summary>
/// To establish principal identity. 
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public class UserAuthenticateAttribute() : AuthenticateAttribute(true)
{
    public override bool Do(WebContext wc)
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

        // redirect to custom form authentication
        wc.GiveRedirect("/login?url=" + HttpUtility.UrlEncode(wc.Url));
        return false;
    }

    public override async Task<bool> DoAsync(WebContext wc) => throw new NotImplementedException();
}
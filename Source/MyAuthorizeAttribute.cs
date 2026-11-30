using System;
using ChainFX.Web;

namespace ChainBox;

/// <summary>
/// To implement principal authorization of access to the target resources.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, Inherited = false)]
public class MyAuthorizeAttribute : AuthorizeAttribute
{
    public MyAuthorizeAttribute(short typ = 0)
    {
        Realm = typ;
    }

    public override bool DoCheck(WebContext wc, out bool governed)
    {
        var prin = (User)wc.Principal;

        governed = false;

        var typ = Realm;
        if (typ == 0 || (prin.typ & typ) == typ)
        {
            return true;
        }

        return false;
    }
}
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Web;

namespace ChainSee;

[UserAuthenticate]
public class PubVarWork : WebWork
{
    protected override void OnCreate(object state)
    {
        base.OnCreate(state);

        if (Fork == null || Tooled == null) return;

        const string PORTAL = "portal";
        var map = (Map<short, string>)Fork.Associate(PORTAL);
        if (map == null)
        {
            map = new();
            foreach (var wa in Tooled)
            {
                if (wa.Tool.IsAnchorTag)
                {
                    map.Add(wa.Status, wa.Label);
                }
            }
            Fork.Associate(PORTAL, map);
        }
    }

    /// <summary>
    /// The home for a mch or mkt.
    /// </summary>
    public virtual async Task @default(WebContext wc, int mktid = 0)
    {
        wc.GivePage(200, h => { },
            true,
            60,
            title: "",
            onload: "buyRecalc();" // init
        );
    }
}
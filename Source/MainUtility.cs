using System;
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Data;
using ChainFX.Web;
using static ChainFX.CryptoUtility;
using static ChainFX.Data.Storage;
using static ChainFX.Web.WebUtility;

namespace ChainSee;

public static class MainUtility
{
    /// <summary>
    /// based since 2020
    /// </summary>
    public static int ToInt2020(DateTime v)
    {
        return (v.Year - 2020) << 26 |
               v.Month << 22 | // 4 
               v.Day << 17 | // 5
               v.Hour << 12 | // 5
               v.Minute << 6 | // 6 
               v.Second; // 6
    }


    public static DateTime ToDateTime(int v2020)
    {
        return new DateTime(
            (v2020 >> 26) + 2020,
            v2020 >> 22 & 0b1111,
            v2020 >> 17 & 0b11111,
            v2020 >> 12 & 0b11111,
            v2020 >> 6 & 0b111111,
            v2020 & 0b111111
        );
    }

    public static long GetUnixEpochSeconds()
    {
        return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
    }


    public static long Get2000EpochSeconds()
    {
        var v = DateTime.Now;
        return (v.Year - 2000) * 10000000000 +
               v.Month * 100000000 +
               v.Day * 1000000 +
               v.Hour * 10000 +
               v.Minute * 100 +
               v.Second;
    }

    public static double ComputeDistance(double lat1, double lng1, double lat2, double lng2)
    {
        const int EARTH_RADIUS_KM = 6371;

        var dlat = ToRadians(lat2 - lat1);
        var dlng = ToRadians(lng2 - lng1);

        lat1 = ToRadians(lat1);
        lat2 = ToRadians(lat2);

        var a = Math.Sin(dlat / 2) * Math.Sin(dlat / 2) + Math.Sin(dlng / 2) * Math.Sin(dlng / 2) * Math.Cos(lat1) * Math.Cos(lat2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return EARTH_RADIUS_KM * c;

        static double ToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }
    }


    public static HtmlBuilder AICONPOI(this HtmlBuilder h, double x, double y, string title, string addr, string tel = null)
    {
        if (x > 0 && y > 0)
        {
            h.T("<a class=\"icon-link\" href=\"https://apis.map.qq.com/uri/v1/marker?marker=coord:").T(y).T(',').T(x).T(";title:").T(title).T(";addr:").T(addr);
            if (tel != null)
            {
                h.T(";tel:").T(tel);
            }
            h.T("\" onclick=\"return dialog(this,16,false,'").T(title).T("');\">");
        }
        else
        {
            h.T("<a class=\"icon-link inactive\" href=\"javascript:void(0)\">");
        }
        h.T("<i class=\"oi-location\"></i></a>");

        return h;
    }

    public static HtmlBuilder SELECT_SPEC(this HtmlBuilder h, string name, JObj specs, string onchange = null, string css = null)
    {
        h.SELECTLOCAL_(name, local: name, onchange: onchange, required: true, css: css);

        for (int i = 0; i < specs?.Count; i++)
        {
            var spec = specs.EntryAt(i);
            var v = spec.Value;
            if (v.IsObject)
            {
                h.OPTGROUP_(spec.Key);
                var sub = (JObj)v;
                for (int k = 0; k < sub.Count; k++)
                {
                    var e = sub.EntryAt(k);
                    if (e.Value.IsNumber)
                    {
                        h.OPTION(e.Key, e.Key, title: e.Value);
                    }
                }
                h._OPTGROUP();
            }
            else
            {
                if (spec.Value.IsNumber)
                {
                    h.OPTION(spec.Key, spec.Key, title: spec.Value);
                }
            }
        }

        h._SELECT();

        return h;
    }


    public static HtmlBuilder AICON(this HtmlBuilder h, string href, string icon, bool disabled = false, string css = null)
    {
        h.T("<a class=\"icon-link");
        if (css != null)
        {
            h.T(' ').T(css);
        }

        if (disabled)
        {
            h.T(" inactive");
        }

        h.T("\" href=\"").T(disabled ? "javascript:void(0)" : href).T("\"><i class=\"").T(icon).T("\"></i></a>");
        return h;
    }

    public static HtmlBuilder ATEL(this HtmlBuilder h, string tel, string label = null, string css = null)
    {
        h.T("<a ");
        if (label == null)
        {
            h.T(" uk-icon=\"receiver\" class=\"uk-icon-button uk-circle");
        }

        if (css != null)
        {
            if (label != null)
            {
                h.T(" class=\"");
            }

            h.T(' ');
            h.T(css);
        }

        h.T("\" href=\"tel:").T(tel).T("\">");
        if (label != null)
        {
            h.T(label);
        }

        h.T("</a>");
        return h;
    }

    public static HtmlBuilder ACALL(this HtmlBuilder h, string css = null)
    {
        h.T("<a class=\"icon-link");
        if (css != null)
        {
            h.T(' ');
            h.T(css);
        }

        h.T("\" href=\"javascript:vcall()\"><i class=\"oi-call\"></i></a>");
        return h;
    }

    public static HtmlBuilder AVCALL(this HtmlBuilder h, string css = null)
    {
        h.T("<a uk-icon=\"video-camera\" class=\"uk-icon-button uk-circle uk-light");
        if (css != null)
        {
            h.T(' ');
            h.T(css);
        }

        h.T("\" href=\"javascript:vcall()\"></a>");
        return h;
    }

    public static HtmlBuilder POI_(this HtmlBuilder h, double x, double y, string title, string addr, string tel = null)
    {
        h.T("<a class=\"\" href=\"http://apis.map.qq.com/uri/v1/marker?marker=coord:").T(y).T(',').T(x).T(";title:").T(title).T(";addr:").T(addr);
        if (tel != null)
        {
            h.T(";tel:").T(tel);
        }

        h.T("&referer=\">");
        return h;
    }

    public static HtmlBuilder _POI(this HtmlBuilder h)
    {
        h.T("</a>");
        return h;
    }

    public static HtmlBuilder MASKNAME(this HtmlBuilder h, string name)
    {
        for (int i = 0; i < name?.Length; i++)
        {
            var c = name[i];
            if (i == 0)
            {
                h.T(c);
            }
            else
            {
                h.T('Ｘ');
            }
        }

        return h;
    }


    public static string ComputeCredential(string tel, string password)
    {
        string v = tel + ":" + password;
        return MD5(v);
    }


    public static void SetUserCookies(this WebContext wc, User o, int maxage = 0)
    {
        if (o == null)
        {
            return;
        }

        // get root domain name for cookies
        var host = wc.Header("Host");
        var domain = GetDomainName(host);

        // set user token 
        var user = ToWebToken(o);
        wc.SetCookie(nameof(user), user, maxage, domain);

        // set tickets token
        var arr = LoadLatest<PmTicket>(o.id, 0, 12);
        var tickets = arr.ToJsonString();
        wc.SetCookie(nameof(tickets), tickets, maxage, domain);
    }


    public static void TOP_NAV_BAR(this HtmlBuilder h, Map<string, WebAction> actions, WebAction cur, Predicate<WebAction> filter = null)
    {
        h.T("<header id=\"navbar\" class=\"topbar\">");

        h.NAVPAD(actions, cur, filter);

        h.ADIALOG_("/my//", mode: ToolAttribute.MOD_ASTACK, false, "我的空间").ICON("oi-user-circle w5 h5 b1 p6")._A();

        h._TOPBAR();
    }

    public static void BOTTOM_NAV_BAR(this HtmlBuilder h, string uri, short cur, Map<short, Lex> tags)
    {
        h.T("<div class=\"place\"></div>");
        h.T("<footer id=\"subnav\" class=\"bottombar\">");

        h.SUBNAV(uri, cur, tags, filter: (k, v) => v.IsTag);

        h.T("</footer>");
    }

    public static async Task GiveOrPutImg(this WebContext wc, string table, string column, bool shared, int maxage)
    {
        int id = wc[0];
        if (wc.IsGet)
        {
            await using var dc = NewDbContext();
            dc.Sql("SELECT ").T(column).T(" FROM ").T(table).T(" WHERE id = $1");
            if (await dc.QueryTopAsync(p => p.Set(id)))
            {
                dc.Let(out byte[] bytes);
                if (bytes == null) wc.Give(204); // no content 
                else wc.Give(200, new WebStaticContent(bytes), shared, maxage);
            }
            else
            {
                wc.Give(404, null, shared, maxage); // not found
            }
        }
        else // POST
        {
            var f = await wc.ReadAsync<Form>();
            ArraySegment<byte> img = f[nameof(img)];
            await using var dc = NewDbContext();
            dc.Sql("UPDATE ").T(table).T(" SET ").T(column).T(" = $1 WHERE id = $2");
            if (await dc.ExecuteAsync(p => p.Set(img).Set(id)) > 0)
            {
                wc.Give(200); // ok
            }
            else
                wc.Give(500); // internal server error
        }
    }
}
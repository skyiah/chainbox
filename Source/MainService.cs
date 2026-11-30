using System.Threading.Tasks;
using System.Web;
using ChainFX;
using ChainFX.Web;
using static ChainFX.Data.Storage;

namespace ChainBox;

/// <summary>
/// The web root.
/// </summary>
public class MainService : WebService
{
    protected override void OnCreate(object state)
    {
        //
        // pub

        // CreateWork<PubUserWork>("user");
    }


    public void @default(WebContext wc)
    {
        string tel = FrameworkApp.Party.Tel;
        string tip = FrameworkApp.Party.Tip;
        string icp = FrameworkApp.Custom[nameof(icp)];

        var regs = Grab<short, Reg>();

        wc.GivePage(200, h =>
            {
                // topbar
                h.TOPBAR_("between p5");
                if (tip != null) h.H4_().T(tip)._H4();
                if (tel != null) h.SMALL_().ATEL(tel, "☏ " + tel)._SMALL();
                h.A_("/my//").ICON("oi-user-circle w5 h5 b1 p6")._A();
                h._TOPBAR();

                h.SECTION_(css: "#explorer center").IMG("/explorer.webp")._SECTION();
                h.SCRIPT_();
                h.T("createExplorer([");

                h.BOTTOMBAR_();
                h.SMALL_().A_(href: "https://beian.miit.gov.cn/").T(icp)._A()._SMALL();
                h._BOTTOMBAR();
            },
            true, 720, title: FrameworkApp.Party.Name
        );
    }


    public void @catch(WebContext wc)
    {
        var err = wc.Error;

        if (err is ForbiddenException ex)
        {
            wc.GivePage(403, h =>
                {
                    h.ALERT(head: "⛔ 没有访问权限", p: "此功能需要授权后才能使用，请联系您的管理员");
                    h.DIV_("p3 col").P_("flex").SPAN("如果确定已经授权，请刷新权限").SP().BUTTON_("/my//acct-1", onclick: "call(this); this.disabled=true; return false;", css: "circle").ICON("oi-refresh")._BUTTON()._P()._DIV();
                },
                title: "访问异常", shared: false, maxage: 30
            );
        }
        else
        {
            wc.GiveText(500, err.Message, err.StackTrace, shared: false, maxage: 30);
        }
    }

    public async Task login(WebContext wc)
    {
        string tel = null;
        string password = null;
        string url;
        if (wc.IsGet)
        {
            wc.GivePage(200, h =>
            {
                url = wc.Query[nameof(url)];
                url = HttpUtility.UrlDecode(url);

                h.HEADER_("center p4").ICON("oi-me c1 w2 h2", span: true)._HEADER();
                h.FORM_().FIELDSUL_(css: "card");
                h.LI_().TEXT("手机号", nameof(tel), tel, pattern: "[0-9]+", max: 11, min: 11, required: true);
                h.LI_().PASSWORD("密码", nameof(password), password, max: 12, min: 3)._LI();
                h._FIELDSUL();
                h.ALERT("注：新用户请通过微信服务号注册");
                h.HIDDEN(nameof(url), url);
                h.BOTTOMBAR_().BUTTON("登录", nameof(login), onclick: "submit(this);")._BOTTOMBAR();
                h._FORM();
            }, title: "用户登录");
        }
        else // POST
        {
            var f = await wc.ReadAsync<Form>();
            tel = f[nameof(tel)];
            password = f[nameof(password)];
            url = f[nameof(url)];

            var credential = MainUtility.ComputeCredential(tel, password);

            await using var dc = NewDbContext();
            var prin = await dc.QueryTopAsync<User>("SELECT * FROM user_vw WHERE tel = $1", p => p.Set(tel));

            if (prin == null || !credential.Equals(prin.credential))
            {
                wc.GiveRedirect(nameof(login));
                return;
            }

            // successfully signed in
            wc.Principal = prin;

            wc.SetUserCookies(prin);

            wc.GiveRedirect(url ?? "/");
        }
    }
}
using System.Collections.Generic;
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Data;
using ChainFX.Web;
using static ChainFX.Web.Modal;
using static ChainFX.Data.Storage;

namespace ChainSee;

public abstract class UserWork<V> : WebWork where V : UserVarWork, new()
{
    protected override void OnCreate(object state)
    {
        CreateVarWork<V>(state: StateObject);
    }

    protected static void MainGrid(HtmlBuilder h, IList<User> lst, bool? adm, short status = -1)
    {
        h.MAIN_("grid");
        foreach (var o in lst)
        {
            h.ARTICLE_(css: "card sm");
            h.IMG("/avatar/", o.id, ".webp", css: "w-5 circle");
            h.ASIDE_();
            h.H4_().T(o.name);
            if (adm.HasValue)
            {
                var role = adm.Value ? User.Roles[o.admly] : User.Roles[o.oply];
                h.EM(role);
            }
            h._H4();
            h.Q(o.tel);
            var stu = status == -1 ? o.status : status;
            h.VARTOOLNAV(o.id, status: stu, state: o.ToState());
            h._ASIDE();
            h._ARTICLE();
        }
        h._MAIN();
    }
}

public class PubUserWork : UserWork<PubUserVarWork>
{
    public async Task @default(WebContext wc)
    {
    }
}

#if EN
[Ux("Permissions")]
#else
[Ux("人员权限")]
#endif
public class AdmPemWork : UserWork<AdmPemVarWork>
{
    public override async Task<(int? minor, int? major)> Badge(int key, DbContext dc)
    {
        if (await dc.QueryTopAsync("SELECT count(id) FROM user_vw WHERE admly > 0"))
        {
            dc.Let(out int v);
            return (null, v);
        }
        return default;
    }

    [Ux, Tool(Anchor)]
    public async Task @default(WebContext wc)
    {
        await using var dc = NewDbContext();
        var lst = await dc.QueryAsync<User>("SELECT * FROM user_vw WHERE admly > 0");
        wc.GivePage(200, h =>
        {
            h.TOOLBAR();

            MainGrid(h, lst, true);
        }, false, 12);
    }

    [Ux(tip: "添加", icon: "oi-add-friends"), Tool(ButtonShow)]
    public async Task add(WebContext wc, int cmd)
    {
        short admly = 0;
        if (wc.IsGet)
        {
            string tel = wc.Query[nameof(tel)];

            wc.GivePane(200, h =>
            {
                h.FORM_(css: "p5");

                h.FIELDSUL_("添加人员权限");
                h.LI_().TEXT("手机号", nameof(tel), tel, pattern: "[0-9]+", max: 11, min: 11, required: true).BUTTON("查找用户", nameof(add), 1, post: false, onclick: "refresh(this,event);")._LI();
                h._FIELDSUL();

                if (cmd == 1) // search user
                {
                    using var dc = NewDbContext();
                    var o = dc.QueryTop<User>("SELECT * FROM user_vw WHERE tel = $1", p => p.Set(tel));
                    if (o != null)
                    {
                        h.FIELDSUL_();
                        h.HIDDEN(nameof(o.id), o.id);
                        h.LI_().FIELD("用户名称", o.name)._LI();
                        if (o.admly > 0)
                        {
                            h.LI_().FIELD("现有权限", User.Roles[o.admly])._LI();
                        }
                        else
                        {
                            h.LI_().FIELD("现有权限", "（无）")._LI();
                        }
                        h.LI_().SELECT("权限", nameof(admly), admly, User.Roles, filter: (k, _) => k > 0)._LI();
                        h._FIELDSUL();
                        h.BOTTOMBAR_().BUTTON("确认", nameof(add), 2)._BOTTOMBAR();
                    }
                }
                h._FORM();
            });
        }
        else // POST
        {
            var f = await wc.ReadAsync<Form>();
            int id = f[nameof(id)];
            admly = f[nameof(admly)];

            await using var dc = NewDbContext();
            await dc.ExecuteAsync("UPDATE user_vw SET admly = $1 WHERE id = $2", p => p.Set(admly).Set(id));

            wc.Give(200);
        }
    }
}

#if EN
[Ux("Users")]
#else
[Ux("用户")]
#endif
public class AdmUserWork : UserWork<AdmUserVarWork>
{
    public override async Task<(int? minor, int? major)> Badge(int key, DbContext dc)
    {
        if (await dc.QueryTopAsync("SELECT reltuples::int FROM pg_class WHERE relname = 'user'"))
        {
            dc.Let(out int v);
            return (null, v);
        }
        return default;
    }

    [Ux("", icon: "oi-info", status: 1), Tool(Anchor)]
    public async Task @default(WebContext wc)
    {
        await using var dc = NewDbContext();
        var num = (int)(await dc.ScalarAsync("SELECT reltuples::int FROM pg_class WHERE relname = 'user'"));
        wc.GivePage(200, h =>
        {
            h.TOOLBAR();

            h.ALERT("平台用户总数： " + num);
        });
    }

    [Ux("用户管理", status: 2), Tool(Anchor)]
    public async Task lst(WebContext wc, int page)
    {
        await using var dc = NewDbContext();
        var lst = await dc.QueryAsync<User>("SELECT * FROM user_vw OFFSET $1 * 20 LIMIT 20",
            p => p.Set(page)
        );
        wc.GivePage(200, h =>
        {
            h.TOOLBAR();
            if (lst == null)
            {
                h.ALERT("尚无用户");
                return;
            }
            MainGrid(h, lst, null);
            h.PAGINATOR(lst.Count == 20);
        }, false, 6);
    }

    [Ux(tip: "查询", icon: "oi-search", status: 4), Tool(AnchorPrompt)]
    public async Task search(WebContext wc)
    {
        bool inner = wc.Query[nameof(inner)];
        string tel = null;
        if (inner)
        {
            wc.GivePane(200, h =>
            {
                h.FORM_().FIELDSUL_("用户账号");
                h.LI_().TEXT("手机号", nameof(tel), tel, pattern: "[0-9]+", max: 11, min: 11, required: true)._LI();
                h._FIELDSUL()._FORM();
            });
        }
        else // OUTER
        {
            tel = wc.Query[nameof(tel)];
            await using var dc = NewDbContext();
            var lst = await dc.QueryAsync<User>("SELECT * FROM user_vw WHERE tel = $1",
                p => p.Set(tel)
            );
            List<User> refs = null;
            if (lst != null)
            {
                refs = await dc.QueryAsync<User>("SELECT * FROM user_vw WHERE refid = $1 LIMIT 30",
                    p => p.Set(lst[0].id)
                );
            }
            wc.GivePage(200, h =>
            {
                h.TOOLBAR();
                if (lst == null)
                {
                    h.ALERT("无此用户");
                    return;
                }
                MainGrid(h, lst, null);
                if (refs != null)
                {
                    h.SECTION_("card between b0").MARK($"推荐用户数 {refs.Count}", css: "strong").SPAN_().SMALL("通过扫推荐码注册的用户数")._SPAN()._SECTION();
                    MainGrid(h, refs, null);
                }
            }, false, 30);
        }
    }
}
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Web;
using static ChainFX.Web.Modal;
using static ChainFX.Data.Storage;

namespace ChainSee;

public abstract class UserVarWork : WebWork
{
    public async Task @default(WebContext wc)
    {
        int uid = wc[0];

        await using var dc = NewDbContext();
        var o = await dc.QueryTopAsync<User>("SELECT * FROM user_vw WHERE id = $1", p => p.Set(uid));

        wc.GivePane(200, h =>
        {
            h.UL_();

            h.LI_().FIELD("用户名", o.name)._LI();
            h.LI_().FIELD("电话", o.tel)._LI();
            h.LI_().FIELD("平台权限", User.Roles[o.admly])._LI();
            h.LI_().FIELD("机构权限", User.Roles[o.oply])._LI();

            h.LI_().FIELD("状态", o.status, User.Statuses).FIELD2("创建", o.creator, o.created, sep: '\n')._LI();
            h.LI_().FIELD2("调整", o.adapter, o.adapted, sep: '\n').FIELD2(o.IsVoid ? "删除" : "上线", o.oker, o.oked, sep: '\n')._LI();

            h._UL();

            h.TOOLBAR();
        });
    }
}

public class PubUserVarWork : UserVarWork
{
}

public class AdmUserVarWork : UserVarWork
{
    [Ux(tip: "高级设置", icon: "oi-star"), Tool(ButtonShow)]
    public async Task pro(WebContext wc)
    {
        short typ;
        int id = wc[0];
        if (wc.IsGet)
        {
            await using var dc = NewDbContext();
            await dc.QueryTopAsync("SELECT typ FROM user_vw WHERE id = $1", p => p.Set(id));
            dc.Let(out typ);

            wc.GivePane(200, h =>
            {
                h.FORM_(css: "p5").FIELDSUL_("设置专业类型");
                h.LI_().SELECT("专业类型", nameof(typ), typ, User.Typs, required: true)._LI();
                h._FIELDSUL().BOTTOMBAR_().BUTTON("确认", nameof(pro))._BOTTOMBAR()._FORM();
            });
        }
        else
        {
            var f = (await wc.ReadAsync<Form>());
            typ = f[nameof(typ)];
            await using var dc = NewDbContext();
            await dc.ExecuteAsync("UPDATE user_vw SET typ = $1 WHERE id = $2", p => p.Set(typ).Set(id));

            wc.Give(200);
        }
    }

    private static readonly string[] HEADS =
    [
        "情况说明", "问题告知", "异常提醒", "待您确认", "收到反馈", "方案通知", "处理进展", "处置完成", "补偿通知", "回访告知", "重要提示", "变更通知"
    ];
}

public class AdmPemVarWork : UserVarWork
{
    [Ux(tip: "删除人员权限", icon: "oi-delete"), Tool(ButtonConfirm)]
    public async Task rm(WebContext wc)
    {
        int uid = wc[0];

        await using var dc = NewDbContext();
        await dc.ExecuteAsync("UPDATE user_vw SET admly = 0 WHERE id = $1", p => p.Set(uid));

        wc.Give(205); // reset content
    }
}
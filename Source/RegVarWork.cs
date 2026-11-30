using System;
using System.Threading.Tasks;
using ChainFX.Data;
using ChainFX.Web;
using static ChainFX.Web.Modal;
using static ChainFX.Data.Storage;

namespace ChainBox;

public abstract class RegVarWork : WebWork
{
}

public class AdmlyRegVarWork : RegVarWork
{
    [Ux(icon: "oi-info", status: 1 | 2), Tool(ButtonShow)]
    public async Task bas(WebContext wc)
    {
        short id = wc[0];
        if (wc.IsGet)
        {
            await using var dc = NewDbContext();
            dc.Sql("SELECT ").collst(Reg.Empty).T(" FROM regs WHERE id = $1");
            var o = await dc.QueryTopAsync<Reg>(p => p.Set(id));

            wc.GivePane(200, h =>
            {
                h.FORM_().FIELDSUL_("区域属性");

                h.LI_().TEXT("名称", nameof(o.name), o.name, min: 2, max: 10, required: true)._LI();
                h.LI_().TEXTAREA("简述", nameof(o.tip), o.tip, min: 2, max: 40)._LI();
                h.LI_().NUMBER("排序", nameof(o.sort), o.sort, min: 1, max: 99)._LI();

                h._FIELDSUL().FIELDSUL_();

                h.LI_().FIELD("状态", o.status, Reg.Statuses).FIELD2("创建", o.creator, o.created, sep: '\n')._LI();
                h.LI_().FIELD2("调整", o.adapter, o.adapted, sep: '\n').FIELD2(o.IsVoid ? "作废" : "上线", o.oker, o.oked, sep: '\n')._LI();

                h._FIELDSUL()._FORM();
            });
        }
        else
        {
            var o = await wc.ReadObjectAsync<Reg>();
            await using var dc = NewDbContext();
            dc.Sql("UPDATE regs")._SET_(o).T(" WHERE id = ").P();
            await dc.ExecuteAsync(p =>
            {
                o.Write(p);
                p.Set(id);
            });
            wc.Give(200);
        }
    }

    [Ux(tip: "上线", icon: "oi-arrow-up", status: 1 | 2), Tool(ButtonConfirm)]
    public async Task ok(WebContext wc)
    {
        int id = wc[0];
        var prin = (User)wc.Principal;

        using var dc = NewDbContext();
        dc.Sql("UPDATE regs SET status = 4, oked = $1, oker = $2 WHERE id = $3 AND status BETWEEN 1 AND 2");
        await dc.ExecuteAsync(p => p.Set(DateTime.Now).Set(prin.name).Set(id));

        wc.Give(200);
    }

    [Ux(tip: "下线", icon: "oi-arrow-down", status: 4), Tool(ButtonConfirm)]
    public async Task unok(WebContext wc)
    {
        int id = wc[0];

        using var dc = NewDbContext();
        dc.Sql("UPDATE regs SET status = 2, oked = NULL, oker = NULL WHERE id = $1 AND status = 4")._IIF_(wc);
        await dc.ExecuteAsync(p => p.Set(id));

        wc.Give(200);
    }
}
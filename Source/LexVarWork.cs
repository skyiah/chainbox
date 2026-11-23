using System;
using System.Threading.Tasks;
using ChainFX.Data;
using ChainFX.Web;
using static ChainFX.Web.Modal;
using static ChainFX.Data.Storage;

namespace ChainSee;

public abstract class LexVarWork : WebWork
{
}

public class AdmLexVarWork : LexVarWork
{
    public async Task @default(WebContext wc, int typ)
    {
        short id = wc[0];

        await using var dc = NewDbContext();
        var o = await dc.QueryTopAsync<Lex>("SELECT * FROM lex WHERE id = $1", p => p.Set(id));

        wc.GivePane(200, h =>
        {
            h.UL_("card");
            h.LI_().FIELD("名称", o.name)._LI();
            h.LI_().FIELD("简述", o.tip)._LI();
            h.LI_().FIELD("序号", o.sort)._LI();
            h.LI_().FIELD("状态", o.status, DbEntity.Statuses).FIELD2("创建", o.creator, o.created, sep: '\n')._LI();
            h.LI_().FIELD2("调整", o.adapter, o.adapted, sep: '\n').FIELD2(o.IsVoid ? "作废" : "发布", o.oker, o.oked, sep: '\n')._LI();
            h._UL();

            h.TOOLBAR(status: o.Status, state: o.ToState());
        }, false, 6);
    }

    [Ux(icon: "oi-info", status: 1 | 2), Tool(ButtonShow)]
    public async Task bas(WebContext wc)
    {
        short id = wc[0];
        if (wc.IsGet)
        {
            await using var dc = NewDbContext();
            var o = await dc.QueryTopAsync<Lex>("SELECT * FROM lex WHERE id = $1", p => p.Set(id));

            wc.GivePane(200, h =>
            {
                h.FORM_().FIELDSUL_("商品标号");

                h.LI_().TEXT("名称", nameof(o.name), o.name, min: 2, max: 10, required: true)._LI();
                h.LI_().TEXTAREA("简述", nameof(o.tip), o.tip, min: 2, max: 40)._LI();
                h.LI_().NUMBER("排序", nameof(o.sort), o.sort, min: 1, max: 99)._LI();

                h._FIELDSUL()._FORM();
            });
        }
        else
        {
            var o = await wc.ReadObjectAsync<Lex>();
            await using var dc = NewDbContext();
            dc.Sql("UPDATE lex ")._SET_(o).T(" WHERE id = ").P();
            await dc.ExecuteAsync(p =>
            {
                o.Write(p);
                p.Set(id);
            });
            wc.Give(200);
        }
    }

    [Ux(tip: "启用", icon: "oi-arrow-up", status: 1 | 2), Tool(ButtonConfirm)]
    public async Task ok(WebContext wc)
    {
        string id = wc[0];
        var prin = (User)wc.Principal;

        await using var dc = NewDbContext();
        dc.Sql("UPDATE lex SET status = 4, oked = $1, oker = $2 WHERE name = $3 AND status BETWEEN 1 AND 2");
        await dc.ExecuteAsync(p => p.Set(DateTime.Now).Set(prin.name).Set(id));

        wc.Give(200);
    }

    [Ux(tip: "禁用", icon: "oi-arrow-down", status: 4), Tool(ButtonConfirm)]
    public async Task nok(WebContext wc)
    {
        int id = wc[0];

        await using var dc = NewDbContext();
        dc.Sql("UPDATE lex SET status = 2, oked = NULL, oker = NULL WHERE id = $1 AND status = 4")._IIF_(wc);
        await dc.ExecuteAsync(p => p.Set(id));

        wc.Give(200);
    }
}
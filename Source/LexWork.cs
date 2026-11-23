using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Web;
using static ChainFX.Data.DbEntity;
using static ChainFX.Web.Modal;
using static ChainFX.Data.Storage;

namespace ChainSee;

public abstract class LexWork : WebWork
{
    protected static void MainGrid(HtmlBuilder h, IList<Lex> arr)
    {
        h.MAIN_("grid");
        foreach (var o in arr)
        {
            h.ARTICLE_(css: "card");

            h.ASIDE_();
            h.HEADER_().H4(o.name).EM(Statuses[o.status], css: o.IsOff ? "gray" : null)._HEADER();
            h.Q(o.tip);
            h.VARTOOLNAV(o.Key, status: o.status, state: o.ToState());
            h._ASIDE();

            h._ARTICLE();
        }
        h._MAIN();
    }
}

#if EN
[Ux("Lexs")]
#else
[Ux("词汇表")]
#endif
public class AdmLexWork : LexWork
{
    protected override void OnCreate(object state)
    {
        CreateVarWork<AdmLexVarWork>();
    }

    [Ux("商品标签", status: 1), Tool(Anchor)]
    public async Task @default(WebContext wc)
    {
        await using var dc = NewDbContext();

        var lst = await dc.QueryAsync<Lex>("SELECT * FROM lex WHERE typ = 1 ORDER BY sort");

        wc.GivePage(200, h =>
        {
            h.TOOLBAR(subscript: Lex.TYP_TAG);

            if (lst == null)
            {
                h.ALERT("尚无商品标签");
                return;
            }

            MainGrid(h, lst);
        }, false, 15);
    }

    [Ux("系统词汇", status: 2), Tool(Anchor)]
    public async Task term(WebContext wc)
    {
        await using var dc = NewDbContext();
        var lst = await dc.QueryAsync<Lex>("SELECT * FROM lex WHERE typ = 2 ORDER BY sort");

        wc.GivePage(200, h =>
        {
            h.TOOLBAR(subscript: Lex.TYP_HOT);

            if (lst == null)
            {
                h.ALERT("尚无已下线的系统词汇");
                return;
            }

            MainGrid(h, lst);
        }, false, 15);
    }

    [Ux(tip: "新建", icon: "oi-add", status: 1 | 2), Tool(ButtonShow)]
    public async Task @new(WebContext wc, int typ)
    {
        var prin = (User)wc.Principal;
        var o = new Lex
        {
            typ = (short)typ,
            created = DateTime.Now,
            creator = prin.name,
        };
        if (wc.IsGet)
        {
            wc.GivePane(200, h =>
            {
                h.FORM_(css: "p5").FIELDSUL_("新建" + Lex.Typs[(short)typ]);

                h.LI_().TEXT("名称", nameof(o.name), o.name, min: 2, max: 10, required: true)._LI();
                h.LI_().TEXTAREA("简述", nameof(o.tip), o.tip, min: 2, max: 40)._LI();
                h.LI_().NUMBER("排序", nameof(o.sort), o.sort, min: 1, max: 99)._LI();

                h._FIELDSUL().BOTTOMBAR_().BUTTON("确认", nameof(@new), subscript: typ)._BOTTOMBAR()._FORM();
            });
        }
        else // POST
        {
            const short msk = MSK_BORN | MSK_EDIT;
            o = await wc.ReadObjectAsync(msk, instance: o);
            await using var dc = NewDbContext();
            dc.Sql("INSERT INTO lex ")._VALUES_(Lex.Empty, msk);
            await dc.ExecuteAsync(p => o.Write(p, msk));

            wc.Give(201);
        }
    }
}
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ChainFX;
using ChainFX.Web;
using static ChainFX.Data.DbEntity;
using static ChainFX.Web.Modal;
using static ChainFX.Data.Storage;

namespace ChainBox;

public abstract class RegWork : WebWork
{
    protected static void MainGrid(HtmlBuilder h, IEnumerable<Reg> arr)
    {
        h.MAIN_("grid");
        foreach (var o in arr)
        {
            h.ARTICLE_(css: "card sm");

            h.HEADER_().H4(o.name).EM(Statuses[o.status], css: o.IsOff ? "gray" : null)._HEADER();
            h.Q(o.tip);
            h.VARTOOLNAV(o.Key, status: o.status, state: o.ToState());

            h._ARTICLE();
        }

        h._MAIN();
    }
}

#if EN
[Ux("Regions")]
#else
[Ux("区域定义")]
#endif
public class AdmRegWork : RegWork
{
    protected override void OnCreate(object state)
    {
        CreateVarWork<AdmlyRegVarWork>();
    }

    [Ux("地域"), Tool(Anchor)]
    public async Task @default(WebContext wc)
    {
        await using var dc = NewDbContext();
        var lst = await dc.QueryAsync<Reg>("SELECT * FROM reg WHERE typ = 1 ORDER BY status DESC, id");

        wc.GivePage(200, h =>
        {
            h.TOOLBAR();
            if (lst == null)
            {
                h.ALERT("尚无区域");
                return;
            }
            MainGrid(h, lst);
        }, false, 15);
    }


    [Ux(tip: "新建", icon: "oi-add"), Tool(ButtonShow)]
    public async Task @new(WebContext wc)
    {
        var prin = (User)wc.Principal;
        var o = new Reg
        {
            typ = Reg.TYP_DIV,
            created = DateTime.Now,
            creator = prin.name,
        };
        if (wc.IsGet)
        {
            wc.GivePane(200, h =>
            {
                h.FORM_().FIELDSUL_("新建区域");

                h.LI_().TEXT("名称", nameof(o.name), o.name, min: 2, max: 10, required: true)._LI();
                h.LI_().TEXTAREA("简述", nameof(o.tip), o.tip, min: 2, max: 40)._LI();
                h.LI_().NUMBER("排序", nameof(o.sort), o.sort, min: 1, max: 99)._LI();

                h._FIELDSUL().BOTTOMBAR_().BUTTON("确认", nameof(@new))._BOTTOMBAR()._FORM();
            });
        }
        else // POST
        {
            const short msk = MSK_BORN | MSK_EDIT;
            o = await wc.ReadObjectAsync(msk, instance: o);
            await using var dc = NewDbContext();
            dc.Sql("INSERT INTO reg ")._VALUES_(Reg.Empty, msk);
            await dc.ExecuteAsync(p => o.Write(p, msk));

            wc.Give(201);
        }
    }
}
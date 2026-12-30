using System.Linq;
using AutoMapper;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Domain;
using Claw.Modules.Eshop.Helper;
using System.Collections.Generic;
using System.Web.UI.WebControls;
using System;
using Claw.Modules.Eshop.Models;
using System.Globalization;

namespace Claw.Modules.Eshop.DAL { internal class ProductMgr : Report.DAL.ProductMgr { } }

namespace Claw.Modules.Eshop.Report.DAL
{
    public class ProductMgr : Product.DAL.ProductMgr
    {
        #region GetAll

        /// <summary>
        /// [Cpos], categoryid less than 0: include products of descendant cate
        /// </summary>
        public static List<System.Tuple<Domain.Product, Variant>> GetAllDom3(IDB db, string langCode, int? statusid, bool? featured,
            int pageIndex, int pageSize, out int totalRows, bool? visible = null, SortDirection sortDirection = SortDirection.Ascending,
            string sortField = "Name", int? categoryid = null, int? manufacturerId = null, decimal? priceFrom = null, decimal? priceTo = null,
            bool? visibilityPos = null, string barCode = null, string keyword = null, bool showVariant = false,
            int? id = null, bool? hasQtyOnly = null)
        {
            var lst = Helper.DataCache<Helper.ProductScope, Tuple2<int, List<System.Tuple<Domain.Product, Variant>>>>.Get(
                string.Format("ProductMgr.GetAllDom3:{0}:{1}:{2}:{3}:{4}:{5}:{6}:{7}:{8}:{9}:{10}:{11}:{12}:{13}:{14}:{15}:{16}",
                    langCode, statusid, featured, pageIndex, pageSize, visible, SortDirection.Ascending.Val(), sortField,
                    categoryid, priceFrom, priceTo, visibilityPos, barCode, keyword, showVariant, id, hasQtyOnly), () =>
                    {
                        int total;
                        var ret = GetAllRaw(db, langCode, categoryid, visible, pageIndex, pageSize, out total,
                            sortDirection, sortField, keyword, null, null, statusid, manufacturerId, null, null, null, featured, null, false,
                            null, null, null, null, null, null, null, priceFrom, priceTo, visibilityPos, barCode, showVariant, id, hasQtyOnly: hasQtyOnly);
                        return new Tuple2<int, List<System.Tuple<Domain.Product, Variant>>>(total, ret);
                    }, 1);

            totalRows = lst.Item1;
            return lst.Item2;
        }

        #endregion

    }
}
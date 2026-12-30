using System;
using System.Collections.Generic;
using System.IO;
using System.Linq.Expressions;
using System.Web.Mvc;
using System.Linq;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.Extensions;
using Kendo.Mvc.UI;
using System.Web.UI.WebControls;
using Lucene.Net.Search.Function;
using NHibernate.Exceptions;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using Claw.Modules.Eshop.Report;
using System.Reflection;
using BorderStyle = NPOI.SS.UserModel.BorderStyle;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportGiftCardController : BaseController
    {
        public ReportGiftCardController(IDataService ds) : base(ds) { }

        #region Index

        [ValidateInput(false)]
        public ActionResult Index([DataSourceRequest] DataSourceRequest request, string mode, string lang, ODateTime fromdate, ODateTime todate)
        {
            ViewBag.Settings = GetSettings();
            ViewBag.FromDate = fromdate;
            ViewBag.ToDate = todate;

            ViewBag.EagerData = new GridEagerLoadDataHandler(ListRaw);

            return ClawView("Admin/ReportGiftCardsIndex.cshtml");
        }

        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request)
        {
            TrimReq(request);

            string sortField = "Id";
            var sortDir = SortDirection.Descending;

            GetSortField(request, ref sortField, ref sortDir);

            return Json(ListRaw(request.Page, request.PageSize, sortField, sortDir));
        }
  
        private DataSourceResult ListRaw(int page, int pageSize, string sortField, SortDirection sortDir)
        {
            var fromdate = QParam.GetField<ODateTime>("fromdate", false);
            var todate = QParam.GetField<ODateTime>("todate", false);
            int totalRows;

            var items = ReportMgr.ReportGiftCard(this, fromdate, todate, page, pageSize, out totalRows);

            return new DataSourceResult() { Data = items, Total = totalRows };
        }

        #endregion

        #region Input
        [ValidateInput(false)]
        public ActionResult Input(int id, string lang, string optlang, string mode)
        {
            return RedirectToAction("Input", "GiftCard", new { id, lang, mode });
        }
        #endregion

        #region ViewLog

        public ActionResult ViewLog(int id, string lang, string mode)
        {
            return RedirectToAction("Index", "GiftCardLog", new { GiftCardId = id, lang, mode });
        }

        #endregion

        #region ViewOrder

        public ActionResult ViewOrder(int id, string lang, string mode)
        {
            return RedirectToAction("Input", "Order", new { id, lang, mode });
        }

        #endregion

        #region Export

        [AdminPerm("CatalogBits", PermissionMask.View)]
        public ActionResult Export(ODateTime fromdate, ODateTime todate)
        {
            int totalRows;
            var list = ReportMgr.ReportGiftCard(this, fromdate, todate, 1, int.MaxValue, out totalRows);
            var fileName = string.Format("Giftcard-{0:ddMMyyyy}.xls", DateTime.Now);

            var ret = ToExcel(list, new[] { "Name", "Code", "OrderPaymentName", "OrderId", "Credited", "Amount", "Balance", "IssuedDate", "ExpiredDate", "CreditNote", "Gavekort" });

            return File(ret, "application/vnd.ms-excel", fileName);
        }

        #endregion
    }
}
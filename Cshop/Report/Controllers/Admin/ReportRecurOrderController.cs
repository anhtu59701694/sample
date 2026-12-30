using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Mvc;
using System.Linq;
using Claw.Controls.Attributes;
using Claw.Core.Enumerations;
using Claw.Core.Interfaces;
using Claw.Modules.Eshop.DAL;
using Claw.Modules.Eshop.Helper;
using Claw.Modules.Eshop.Models;
using Kendo.Mvc.UI;
using System.Web.UI.WebControls;
using AutoMapper;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;

namespace Claw.Modules.Eshop.Controllers.Admin
{
    [ClawAuthorize(AdminPermissionType.Eshop, null)]
    public class ReportRecurOrderController : BaseController
    {
        #region ReportRecurOrderController
        public ReportRecurOrderController(IDataService ds) : base(ds)
        {
        }
        #endregion

        #region Index
        [ValidateInput(false)]
        public ActionResult Index(string lang, string mode)
        {
            ViewBag.Settings = GetSettings();

            return ClawView("Admin/ReportRecurOrdersIndex.cshtml");
        }
        #endregion

        #region EditRecurOrder

        [ValidateInput(false)]
        public ActionResult EditRecurOrder(int id, string mode, string lang)
        {
            return RedirectToAction("Input", "RecurOrder", new { id, mode, lang });
        }

        #endregion

        #region ListOrder
        [ValidateInput(false)]
        public ActionResult ListOrder(int id, string lang, string mode)
        {
            return RedirectToAction("Index", "Order", new { RecurOrderId = id, lang, mode });
        }
        #endregion

        #region EditOrder
        [ValidateInput(false)]
        public ActionResult EditOrder(int id, string lang, string mode)
        {
            return RedirectToAction("Input", "Order", new { id, lang, mode });
        }
        #endregion

        #region List

        [ValidateInput(false)]
        public ActionResult List([DataSourceRequest] DataSourceRequest request)
        {
            TrimReq(request);

            int totalRows;
            string sortField = "Id";
            var sortDir = SortDirection.Descending;
            var months = GetParam<int?>("months");

            GetSortField(request, ref sortField, ref sortDir);

            var items = ListRaw(request.Page, request.PageSize, out totalRows, months);

            return Json(new DataSourceResult() { Data = items, Total = totalRows });
        }

        List<ReportRecurOrderModel> ListRaw(int page, int pageSize, out int totalRows, int? months = null)
        {
            return ReportMgr.ReportRecurOrder(this, months, page, pageSize, out totalRows);
        }

        #endregion
    }
}